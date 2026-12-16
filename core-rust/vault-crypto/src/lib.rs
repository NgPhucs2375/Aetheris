use aes_gcm::aead::{rand_core::RngCore, Aead, OsRng, Payload};
use aes_gcm::{Aes256Gcm, KeyInit, Nonce};
use argon2::{Algorithm, Argon2, Params, Version};
use sha2::{Digest, Sha256};
use thiserror::Error;

use std::io::Read;

pub const KEY_LEN: usize = 32;
pub const MAGIC: &[u8; 4] = b"PWV1";
const NONCE_LEN: usize = 12;
const TAG_LEN: usize = 16;
const ZSTD_LEVEL: i32 = 3;
const MAX_DECOMPRESSED_BYTES: usize = 256 * 1024 * 1024;

fn zeroize_slice(buf: &mut [u8]) {
    for byte in buf.iter_mut() {
        unsafe {
            std::ptr::write_volatile(byte, 0);
        }
    }
    std::sync::atomic::compiler_fence(std::sync::atomic::Ordering::SeqCst);
}

#[derive(Debug, Error)]
pub enum VaultError {
    #[error("invalid or corrupted vault blob")]
    InvalidBlob,
    #[error("crypto failure: {0}")]
    Crypto(String),
    #[error("io failure: {0}")]
    Io(String),
}

fn cipher_for(key: &[u8; KEY_LEN]) -> Result<Aes256Gcm, VaultError> {
    Aes256Gcm::new_from_slice(key).map_err(|e| VaultError::Crypto(e.to_string()))
}

pub fn derive_key(password: &[u8], salt: &[u8]) -> Result<[u8; KEY_LEN], VaultError> {
    if salt.len() < 8 {
        return Err(VaultError::Crypto("salt must be at least 8 bytes".into()));
    }

    let params = Params::new(19 * 1024, 2, 1, Some(KEY_LEN))
        .map_err(|e| VaultError::Crypto(e.to_string()))?;
    let argon2 = Argon2::new(Algorithm::Argon2id, Version::V0x13, params);
    let mut key = [0u8; KEY_LEN];
    argon2
        .hash_password_into(password, salt, &mut key)
        .map_err(|e| VaultError::Crypto(e.to_string()))?;
    Ok(key)
}

pub fn sha256_hex(data: &[u8]) -> String {
    let digest = Sha256::digest(data);
    let mut result = String::with_capacity(digest.len() * 2);
    for byte in digest {
        use std::fmt::Write;
        write!(&mut result, "{byte:02x}").expect("writing to a String cannot fail");
    }
    result
}

fn build_full_aad(associated_data: &[u8]) -> Vec<u8> {
    let mut full_aad = Vec::with_capacity(MAGIC.len() + associated_data.len());
    full_aad.extend_from_slice(MAGIC);
    full_aad.extend_from_slice(associated_data);
    full_aad
}

pub fn compress_encrypt(
    plain: &[u8],
    key: &[u8; KEY_LEN],
    associated_data: &[u8],
) -> Result<Vec<u8>, VaultError> {
    let mut compressed =
        zstd::encode_all(plain, ZSTD_LEVEL).map_err(|e| VaultError::Io(e.to_string()))?;
    let cipher = cipher_for(key)?;

    let mut nonce_bytes = [0u8; NONCE_LEN];
    OsRng.fill_bytes(&mut nonce_bytes);

    let full_aad = build_full_aad(associated_data);
    let ciphertext_result = cipher
        .encrypt(
            Nonce::from_slice(&nonce_bytes),
            Payload {
                msg: compressed.as_ref(),
                aad: &full_aad,
            },
        )
        .map_err(|e| VaultError::Crypto(e.to_string()));
    zeroize_slice(&mut compressed);
    let ciphertext = ciphertext_result?;

    let mut blob = Vec::with_capacity(MAGIC.len() + NONCE_LEN + ciphertext.len());
    blob.extend_from_slice(MAGIC);
    blob.extend_from_slice(&nonce_bytes);
    blob.extend_from_slice(&ciphertext);
    Ok(blob)
}

pub fn decrypt_decompress(
    blob: &[u8],
    key: &[u8; KEY_LEN],
    associated_data: &[u8],
) -> Result<Vec<u8>, VaultError> {
    if blob.len() < MAGIC.len() + NONCE_LEN + TAG_LEN || &blob[..MAGIC.len()] != MAGIC {
        return Err(VaultError::InvalidBlob);
    }

    let nonce = Nonce::from_slice(&blob[MAGIC.len()..MAGIC.len() + NONCE_LEN]);
    let ciphertext = &blob[MAGIC.len() + NONCE_LEN..];
    let full_aad = build_full_aad(associated_data);

    let cipher = cipher_for(key)?;
    let mut compressed = cipher
        .decrypt(
            nonce,
            Payload {
                msg: ciphertext,
                aad: &full_aad,
            },
        )
        .map_err(|_| VaultError::InvalidBlob)?;

    let decode_result = (|| -> Result<Vec<u8>, VaultError> {
        let decoder = zstd::stream::read::Decoder::new(compressed.as_slice())
            .map_err(|e| VaultError::Io(e.to_string()))?;
        let mut out = Vec::new();
        decoder
            .take(MAX_DECOMPRESSED_BYTES as u64 + 1)
            .read_to_end(&mut out)
            .map_err(|e| VaultError::Io(e.to_string()))?;
        if out.len() > MAX_DECOMPRESSED_BYTES {
            zeroize_slice(&mut out);
            return Err(VaultError::Io(
                "decompressed payload exceeds maximum allowed size".into(),
            ));
        }
        Ok(out)
    })();
    zeroize_slice(&mut compressed);
    decode_result
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn derive_key_requires_a_valid_salt() {
        assert!(derive_key(b"password", b"short").is_err());
        assert_eq!(derive_key(b"password", b"12345678").unwrap().len(), KEY_LEN);
    }

    #[test]
    fn sha256_hex_returns_lowercase_digest() {
        assert_eq!(
            sha256_hex(b"abc"),
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"
        );
    }

    #[test]
    fn encryption_authenticates_associated_data() {
        let key = [7u8; KEY_LEN];
        let blob = compress_encrypt(b"vault payload", &key, b"document-1").unwrap();

        assert_eq!(
            decrypt_decompress(&blob, &key, b"document-1").unwrap(),
            b"vault payload"
        );
        assert!(decrypt_decompress(&blob, &key, b"document-2").is_err());
    }
}