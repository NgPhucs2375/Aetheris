using System.Runtime.InteropServices;

namespace PersonalWorkspace.Infrastructure.Native;

internal static partial class NativeMethods
{
    private const string Library = "personal_core";

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_version();

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_sha256_hex(byte[] data, nuint len);

    [LibraryImport(Library)]
    internal static partial int personal_core_derive_key(
        byte[] password,
        nuint passwordLen,
        byte[] salt,
        nuint saltLen,
        [Out] byte[] outKey);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_compress_encrypt(
        byte[] data,
        nuint dataLen,
        byte[] key,
        nuint keyLen,
        out nuint outLen);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_decrypt_decompress(
        byte[] data,
        nuint dataLen,
        byte[] key,
        nuint keyLen,
        out nuint outLen);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_schedule_json(byte[] json, nuint len);

    [LibraryImport(Library)]
    internal static partial void personal_core_free_bytes(IntPtr data, nuint len);

    [LibraryImport(Library)]
    internal static partial void personal_core_free_string(IntPtr value);
}
