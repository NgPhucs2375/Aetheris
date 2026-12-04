namespace PersonalWorkspace.Application.Common.Interfaces;

public interface IVaultCryptoService
{
    string Version();
    string Sha256Hex(byte[] data);
    byte[] DeriveKey(string password, byte[] salt);
    byte[] CompressEncrypt(byte[] plain, byte[] key);
    byte[] DecryptDecompress(byte[] blob, byte[] key);
}
