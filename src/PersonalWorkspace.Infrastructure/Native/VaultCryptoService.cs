using System.Runtime.InteropServices;
using System.Text;

namespace PersonalWorkspace.Infrastructure.Native;

public interface IVaultCryptoService
{
    string Version();
    string Sha256Hex(byte[] data);
    byte[] DeriveKey(string password, byte[] salt);
    byte[] CompressEncrypt(byte[] plain, byte[] key);
    byte[] DecryptDecompress(byte[] blob, byte[] key);
}

public sealed class VaultCryptoService : IVaultCryptoService
{
    private const int KeyLength = 32;

    public string Version()
    {
        return PtrToString(NativeMethods.personal_core_version()) ?? "unknown";
    }

    public string Sha256Hex(byte[] data)
    {
        return PtrToString(NativeMethods.personal_core_sha256_hex(data, (nuint)data.Length))
               ?? throw new InvalidOperationException("Native sha256 call failed.");
    }

    public byte[] DeriveKey(string password, byte[] salt)
    {
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        var key = new byte[KeyLength];
        var result = NativeMethods.personal_core_derive_key(
            passwordBytes,
            (nuint)passwordBytes.Length,
            salt,
            (nuint)salt.Length,
            key);

        if (result != 0)
        {
            throw new InvalidOperationException("Native key derivation failed. Salt must be at least 8 bytes.");
        }

        return key;
    }

    public byte[] CompressEncrypt(byte[] plain, byte[] key)
    {
        EnsureKey(key);
        var pointer = NativeMethods.personal_core_compress_encrypt(
            plain,
            (nuint)plain.Length,
            key,
            (nuint)key.Length,
            out var outLength);

        if (pointer == IntPtr.Zero)
        {
            throw new InvalidOperationException("Native encryption failed.");
        }

        return TakeBytes(pointer, outLength);
    }

    public byte[] DecryptDecompress(byte[] blob, byte[] key)
    {
        EnsureKey(key);
        var pointer = NativeMethods.personal_core_decrypt_decompress(
            blob,
            (nuint)blob.Length,
            key,
            (nuint)key.Length,
            out var outLength);

        if (pointer == IntPtr.Zero)
        {
            throw new InvalidOperationException("Native decryption failed: blob corrupted or wrong key.");
        }

        return TakeBytes(pointer, outLength);
    }

    private static void EnsureKey(byte[] key)
    {
        if (key.Length != KeyLength)
        {
            throw new ArgumentException($"Key must be {KeyLength} bytes.", nameof(key));
        }
    }

    private static byte[] TakeBytes(IntPtr pointer, nuint length)
    {
        try
        {
            var buffer = new byte[(int)length];
            Marshal.Copy(pointer, buffer, 0, buffer.Length);
            return buffer;
        }
        finally
        {
            NativeMethods.personal_core_free_bytes(pointer, length);
        }
    }

    private static string? PtrToString(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            return Marshal.PtrToStringUTF8(pointer);
        }
        finally
        {
            NativeMethods.personal_core_free_string(pointer);
        }
    }
}
