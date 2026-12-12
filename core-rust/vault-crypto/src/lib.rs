use aes_gcm::aead::{rand_core::RngCore, Aead, OsRng};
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

pub fn compress_encrypt(plain: &[u8], key: &[u8; KEY_LEN]) -> Result<Vec<u8>, VaultError> {
    let mut compressed = zstd::encode_all(plain, ZSTD_LEVEL).map_err(|e| VaultError::Io(e.to_string()))?;
    let cipher = cipher_for(key)?;

    let mut nonce_bytes = [0u8; NONCE_LEN];
    OsRng.fill_bytes(&mut nonce_bytes);

    let ciphertext_result = cipher
        .encrypt(Nonce::from_slice(&nonce_bytes), compressed.as_ref())
        .map_err(|e| VaultError::Crypto(e.to_string()));
    zeroize_slice(&mut compressed);
    let ciphertext = ciphertext_result?;

    let mut blob = Vec::with_capacity(MAGIC.len() + NONCE_LEN + ciphertext.len());
    blob.extend_from_slice(MAGIC);
    blob.extend_from_slice(&nonce_bytes);
    blob.extend_from_slice(&ciphertext);
    Ok(blob)
}

pub fn decrypt_decompress(blob: &[u8], key: &[u8; KEY_LEN]) -> Result<Vec<u8>, VaultError> {
    if blob.len() < MAGIC.len() + NONCE_LEN + TAG_LEN || &blob[..MAGIC.len()] != MAGIC {
        return Err(VaultError::InvalidBlob);
    }

    let nonce = Nonce::from_slice(&blob[MAGIC.len()..MAGIC.len() + NONCE_LEN]);
    let ciphertext = &blob[MAGIC.len() + NONCE_LEN..];

    let cipher = cipher_for(key)?;
    let mut compressed = cipher
        .decrypt(nonce, ciphertext)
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
            return Err(VaultError::Io("decompressed payload exceeds maximum allowed size".into()));
        }
        Ok(out)
    })();
    zeroize_slice(&mut compressed);
    decode_result
}

pub fn sha256_hex(data: &[u8]) -> String {
    let digest = Sha256::digest(data);
    let mut out = String::with_capacity(digest.len() * 2);
    for byte in digest {
        use std::fmt::Write;
        write!(out, "{byte:02x}").expect("writing to String cannot fail");
    }
    out
}

pub fn derive_key(password: &[u8], salt: &[u8]) -> Result<[u8; KEY_LEN], VaultError> {
    if salt.len() < 8 {
        return Err(VaultError::Crypto("salt must be at least 8 bytes".into()));
    }
    // OWASP-recommended Argon2id baseline: 19 MiB, 2 iterations, 1 lane.
    let params = Params::new(19_456, 2, 1, Some(KEY_LEN)).map_err(|e| VaultError::Crypto(e.to_string()))?;
    let argon = Argon2::new(Algorithm::Argon2id, Version::V0x13, params);

    let mut out = [0u8; KEY_LEN];
    argon
        .hash_password_into(password, salt, &mut out)
        .map_err(|e| VaultError::Crypto(e.to_string()))?;
    Ok(out)
}

#[cfg(test)]
mod tests {
    use super::*;

    const KEY: [u8; KEY_LEN] = [7u8; KEY_LEN];

    #[test]
    fn roundtrip_returns_original_bytes() {
        let plain = b"personal workspace vault document".repeat(1000);
        let blob = compress_encrypt(&plain, &KEY).unwrap();
        assert_eq!(&blob[..4], MAGIC);
        let back = decrypt_decompress(&blob, &KEY).unwrap();
        assert_eq!(back, plain);
    }

    #[test]
    fn tampered_blob_is_rejected() {
        let plain = b"secret".repeat(100);
        let mut blob = compress_encrypt(&plain, &KEY).unwrap();
        let last = blob.len() - 1;
        blob[last] ^= 0xFF;
        assert!(decrypt_decompress(&blob, &KEY).is_err());
    }

    #[test]
    fn wrong_key_is_rejected() {
        let plain = b"secret".repeat(100);
        let blob = compress_encrypt(&plain, &KEY).unwrap();
        let other = [9u8; KEY_LEN];
        assert!(decrypt_decompress(&blob, &other).is_err());
    }

    #[test]
    fn sha256_matches_known_vector() {
        assert_eq!(
            sha256_hex(b"abc"),
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"
        );
    }

    #[test]
    fn derive_key_is_deterministic_per_salt() {
        let a = derive_key(b"master-password", b"0123456789abcdef").unwrap();
        let b = derive_key(b"master-password", b"0123456789abcdef").unwrap();
        let c = derive_key(b"master-password", b"fedcba9876543210").unwrap();
        assert_eq!(a, b);
        assert_ne!(a, c);
    }
}
