using System.Runtime.InteropServices;

namespace PersonalWorkspace.Infrastructure.Native;

internal static partial class NativeMethods
{
    private const string Library = "personal_core";

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_version();

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_sha256_hex(ReadOnlySpan<byte> data, nuint len);

    [LibraryImport(Library)]
    internal static partial int personal_core_derive_key(
        ReadOnlySpan<byte> password,
        nuint passwordLen,
        ReadOnlySpan<byte> salt,
        nuint saltLen,
        Span<byte> outKey);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_compress_encrypt(
        ReadOnlySpan<byte> data,
        nuint dataLen,
        ReadOnlySpan<byte> key,
        nuint keyLen,
        ReadOnlySpan<byte> associatedData,
        nuint associatedDataLen,
        out nuint outLen);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_decrypt_decompress(
        ReadOnlySpan<byte> data,
        nuint dataLen,
        ReadOnlySpan<byte> key,
        nuint keyLen,
        ReadOnlySpan<byte> associatedData,
        nuint associatedDataLen,
        out nuint outLen);

    [LibraryImport(Library)]
    internal static partial IntPtr personal_core_schedule_json(ReadOnlySpan<byte> json, nuint len);

    [LibraryImport(Library)]
    internal static partial void personal_core_free_bytes(IntPtr data, nuint len);

    [LibraryImport(Library)]
    internal static partial void personal_core_free_string(IntPtr value);
}