using System.Runtime.InteropServices;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Infrastructure.Native;

public sealed class VaultCryptoService : IVaultCryptoService
{
    private const int KeyLength = 32;

    public string Version()
    {
        return PtrToString(NativeMethods.personal_core_version()) ?? "unknown";
    }

    public string Sha256Hex(ReadOnlySpan<byte> data)
    {
        return PtrToString(NativeMethods.personal_core_sha256_hex(data, (nuint)data.Length))
               ?? throw new BusinessRuleException(
                   DomainErrorCode.VaultIntegrityFailed,
                   "Tính toán mã băm SHA-256 từ thư viện native thất bại.");
    }

    public byte[] DeriveKey(ReadOnlySpan<byte> passwordUtf8, ReadOnlySpan<byte> salt)
    {
        var key = new byte[KeyLength];
        var result = NativeMethods.personal_core_derive_key(
            passwordUtf8,
            (nuint)passwordUtf8.Length,
            salt,
            (nuint)salt.Length,
            key);

        if (result != 0)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Dẫn xuất khóa mật khẩu thất bại (salt phải tối thiểu 8 byte).");
        }

        return key;
    }

    public byte[] CompressEncrypt(
        ReadOnlySpan<byte> plain,
        ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> associatedData = default)
    {
        EnsureKey(key);
        var pointer = NativeMethods.personal_core_compress_encrypt(
            plain,
            (nuint)plain.Length,
            key,
            (nuint)key.Length,
            associatedData,
            (nuint)associatedData.Length,
            out var outLength);

        if (pointer == IntPtr.Zero)
        {
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                "Nén và mã hóa dữ liệu trong thư viện native thất bại.");
        }

        return TakeBytes(pointer, outLength);
    }

    public byte[] DecryptDecompress(
        ReadOnlySpan<byte> blob,
        ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> associatedData = default)
    {
        EnsureKey(key);
        var pointer = NativeMethods.personal_core_decrypt_decompress(
            blob,
            (nuint)blob.Length,
            key,
            (nuint)key.Length,
            associatedData,
            (nuint)associatedData.Length,
            out var outLength);

        if (pointer == IntPtr.Zero)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                "Giải mã thất bại: sai khóa mật khẩu hoặc tệp đã bị thay đổi.");
        }

        return TakeBytes(pointer, outLength);
    }

    private static void EnsureKey(ReadOnlySpan<byte> key)
    {
        if (key.Length != KeyLength)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                $"Độ dài khóa mã hóa không hợp lệ (yêu cầu đúng {KeyLength} byte).");
        }
    }

    private static byte[] TakeBytes(IntPtr pointer, nuint length)
    {
        try
        {
            if (length > (nuint)Array.MaxLength)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.FileStorageError,
                    "Kích thước dữ liệu giải mã vượt quá giới hạn bộ nhớ cho phép.");
            }

            var buffer = new byte[(int)length];
            if (buffer.Length > 0)
            {
                Marshal.Copy(pointer, buffer, 0, buffer.Length);
            }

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