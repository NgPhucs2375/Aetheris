namespace PersonalWorkspace.Application.Common.Interfaces;

    
public interface IVaultCryptoService
{
    string Version();
    string Sha256Hex(ReadOnlySpan<byte> data);
    byte[] DeriveKey(ReadOnlySpan<byte> passwordUtf8, ReadOnlySpan<byte> salt);
    byte[] CompressEncrypt(ReadOnlySpan<byte> plain, ReadOnlySpan<byte> key, ReadOnlySpan<byte> associatedData = default);
    byte[] DecryptDecompress(ReadOnlySpan<byte> blob, ReadOnlySpan<byte> key, ReadOnlySpan<byte> associatedData = default);
}
