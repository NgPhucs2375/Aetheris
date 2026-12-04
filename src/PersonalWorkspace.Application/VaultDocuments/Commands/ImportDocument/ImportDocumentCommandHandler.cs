using System.Security.Cryptography;
using MediatR;
using PersonalWorkspace.Application.Common;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;
using PersonalWorkspace.Domain.StateMachines;

namespace PersonalWorkspace.Application.VaultDocuments.Commands.ImportDocument;

public sealed class ImportDocumentCommandHandler : IRequestHandler<ImportDocumentCommand, Guid>
{
    private readonly IApplicationDbContext _context;
    private readonly IVaultCryptoService _crypto;

    public ImportDocumentCommandHandler(IApplicationDbContext context, IVaultCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    public async Task<Guid> Handle(ImportDocumentCommand request, CancellationToken cancellationToken)
    {
        var saltBase64 = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "MasterKeySalt",
            () => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16)),
            cancellationToken);

        var vaultRoot = await WorkspaceSettings.GetOrCreateAsync(
            _context,
            "VaultRootPath",
            () => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "PersonalVault"),
            cancellationToken);

        byte[] plain;
        try
        {
            plain = Convert.FromBase64String(request.ContentBase64);
        }
        catch (FormatException)
        {
            throw new DomainException("Nội dung file không hợp lệ.");
        }

        var key = _crypto.DeriveKey(request.Password, Convert.FromBase64String(saltBase64));
        var blob = _crypto.CompressEncrypt(plain, key);
        var checksum = _crypto.Sha256Hex(plain);

        var id = Guid.NewGuid();
        var storedFileName = $"{id:N}.vault";

        try
        {
            Directory.CreateDirectory(vaultRoot);
            await File.WriteAllBytesAsync(Path.Combine(vaultRoot, storedFileName), blob, cancellationToken);
        }
        catch (IOException exception)
        {
            throw new DomainException($"Không ghi được file vault: {exception.Message}");
        }

        var machine = new DocumentStateMachine(DocumentStatus.Draft);
        machine.Secure();

        var document = new VaultDocument
        {
            Id = id,
            Title = request.Title?.Trim() is { Length: > 0 } title ? title : Path.GetFileNameWithoutExtension(request.FileName),
            OriginalFileName = request.FileName,
            VaultFilePath = storedFileName,
            OriginalSizeBytes = plain.Length,
            EncryptedSizeBytes = blob.Length,
            ChecksumSha256 = checksum,
            Tags = request.Tags,
            Folder = request.Folder?.Trim() is { Length: > 0 } folder ? folder : null,
            ContentType = request.ContentType,
            ExtractedText = request.ExtractedText,
            Status = machine.State,
            CreatedAt = DateTime.UtcNow
        };

        _context.VaultDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken);

        return id;
    }
}
