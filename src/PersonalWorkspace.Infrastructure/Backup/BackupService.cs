using System.IO.Compression;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Common.Models;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Infrastructure.Backup;

public sealed class BackupService : IBackupService
{
    private const string ManifestEntryName = "manifest.json";
    private const string DatabaseEntryName = "workspace.db";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _databasePath;

    public BackupService(string databasePath)
    {
        _databasePath = databasePath;
    }

    public string CreateSnapshot(string vaultRootPath)
    {
        var backupFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "PersonalWorkspace",
            "Backups");

        Directory.CreateDirectory(backupFolder);

        var createdAtUtc = DateTime.UtcNow;
        var target = Path.Combine(backupFolder, $"workspace-backup-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
        var tempDatabase = Path.Combine(Path.GetTempPath(), $"pw-backup-{Guid.NewGuid():N}.db");

        try
        {
            using (var source = new SqliteConnection($"Data Source={_databasePath};Pooling=False"))
            {
                source.Open();
                using var destination = new SqliteConnection($"Data Source={tempDatabase};Pooling=False");
                destination.Open();
                source.BackupDatabase(destination);
            }

            var dbStats = ReadDatabaseStats(tempDatabase);
            var vaultFiles = Directory.Exists(vaultRootPath)
                ? Directory.EnumerateFiles(vaultRootPath, "*.vault").ToList()
                : [];

            long totalPayloadBytes = new FileInfo(tempDatabase).Length
                                     + vaultFiles.Sum(path => new FileInfo(path).Length);

            var manifest = new BackupManifestDto(
                SchemaVersion: dbStats.SchemaVersion,
                CreatedAtUtc: createdAtUtc,
                WalletCount: dbStats.WalletCount,
                TransactionCount: dbStats.TransactionCount,
                DocumentCount: dbStats.DocumentCount,
                TaskCount: dbStats.TaskCount,
                TotalSizeBytes: totalPayloadBytes);

            using (var archive = ZipFile.Open(target, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(tempDatabase, DatabaseEntryName, CompressionLevel.Optimal);

                foreach (var file in vaultFiles)
                {
                    archive.CreateEntryFromFile(
                        file,
                        $"vault/{Path.GetFileName(file)}",
                        CompressionLevel.NoCompression);
                }

                var manifestEntry = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
                using var stream = manifestEntry.Open();
                JsonSerializer.Serialize(stream, manifest, JsonOptions);
            }

            return target;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            TryDeleteFile(target);
            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Không tạo được bản sao lưu: {exception.Message}");
        }
        finally
        {
            TryDeleteFile(tempDatabase);
        }
    }

    public BackupManifestDto InspectArchive(string zipFilePath)
    {
        try
        {
            using var archive = ZipFile.OpenRead(zipFilePath);

            if (archive.GetEntry(DatabaseEntryName) is null)
            {
                throw new BusinessRuleException(
                    DomainErrorCode.VaultIntegrityFailed,
                    "Tệp sao lưu không hợp lệ (thiếu cơ sở dữ liệu workspace.db).");
            }

            var manifestEntry = archive.GetEntry(ManifestEntryName)
                                ?? throw new BusinessRuleException(
                                    DomainErrorCode.VaultIntegrityFailed,
                                    "Tệp sao lưu không hợp lệ (thiếu tệp thông tin manifest.json).");

            using var stream = manifestEntry.Open();
            var manifest = JsonSerializer.Deserialize<BackupManifestDto>(stream, JsonOptions)
                           ?? throw new BusinessRuleException(
                               DomainErrorCode.VaultIntegrityFailed,
                               "Không đọc được nội dung manifest.json trong tệp sao lưu.");

            var archiveSize = new FileInfo(zipFilePath).Length;
            return manifest with { TotalSizeBytes = archiveSize };
        }
        catch (BusinessRuleException)
        {
            throw;
        }
        catch (Exception exception) when (exception is InvalidDataException or JsonException or IOException or UnauthorizedAccessException)
        {
            throw new BusinessRuleException(
                DomainErrorCode.VaultIntegrityFailed,
                $"Tệp sao lưu bị hỏng hoặc sai định dạng: {exception.Message}");
        }
    }

    public async Task RestoreSnapshotAsync(string zipFilePath, string vaultRootPath, CancellationToken ct)
    {
        // 1. Kiểm định tính hợp lệ của file .zip trước khi đụng vào dữ liệu hiện tại
        _ = InspectArchive(zipFilePath);

        var sessionId = Guid.NewGuid().ToString("N");
        var tempExtractDir = Path.Combine(Path.GetTempPath(), $"pw-restore-{sessionId}");
        var extractedDbPath = Path.Combine(tempExtractDir, DatabaseEntryName);
        var extractedVaultDir = Path.Combine(tempExtractDir, "vault");

        var dbBackupPath = $"{_databasePath}.{sessionId}.bak";
        var normalizedVaultRoot = Path.GetFullPath(vaultRootPath);
        var vaultBackupDir = $"{Path.TrimEndingDirectorySeparator(normalizedVaultRoot)}.{sessionId}.bak";

        var dbSwapped = false;
        var vaultSwapped = false;

        try
        {
            Directory.CreateDirectory(tempExtractDir);
            Directory.CreateDirectory(extractedVaultDir);

            // 2. Giải nén toàn bộ vào thư mục tạm
            using (var archive = ZipFile.OpenRead(zipFilePath))
            {
                var dbEntry = archive.GetEntry(DatabaseEntryName)!;
                dbEntry.ExtractToFile(extractedDbPath, overwrite: true);

                var fullExtractedVaultRoot = Path.GetFullPath(extractedVaultDir) + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    if (!entry.FullName.StartsWith("vault/", StringComparison.OrdinalIgnoreCase)
                        || string.IsNullOrEmpty(entry.Name)
                        || !entry.Name.EndsWith(".vault", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    ct.ThrowIfCancellationRequested();
                    var destinationFile = Path.GetFullPath(Path.Combine(extractedVaultDir, entry.Name));
                    if (!destinationFile.StartsWith(fullExtractedVaultRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new BusinessRuleException(
                            DomainErrorCode.VaultIntegrityFailed,
                            "Phát hiện đường dẫn tệp không an toàn bên trong gói sao lưu.");
                    }

                    entry.ExtractToFile(destinationFile, overwrite: true);
                }
            }

            // 3. Ngắt toàn bộ pool kết nối SQLite đang mở
            SqliteConnection.ClearAllPools();

            // 4. Đổi tên DB hiện tại sang .bak và nạp DB mới vào
            var dbDirectory = Path.GetDirectoryName(_databasePath);
            if (!string.IsNullOrEmpty(dbDirectory))
            {
                Directory.CreateDirectory(dbDirectory);
            }

            if (File.Exists(_databasePath))
            {
                File.Move(_databasePath, dbBackupPath, overwrite: true);
                TryDeleteFile($"{_databasePath}-wal");
                TryDeleteFile($"{_databasePath}-shm");
                dbSwapped = true;
            }

            File.Move(extractedDbPath, _databasePath, overwrite: true);

            // 5. Hoán đổi thư mục Vault hiện tại sang .bak và đưa thư mục Vault mới vào hoạt động
            if (Directory.Exists(normalizedVaultRoot))
            {
                Directory.Move(normalizedVaultRoot, vaultBackupDir);
                vaultSwapped = true;
            }

            var vaultParent = Path.GetDirectoryName(normalizedVaultRoot);
            if (!string.IsNullOrEmpty(vaultParent))
            {
                Directory.CreateDirectory(vaultParent);
            }

            Directory.Move(extractedVaultDir, normalizedVaultRoot);

            // 6. Phục hồi thành công -> dọn bản .bak dự phòng
            TryDeleteFile(dbBackupPath);
            TryDeleteDirectory(vaultBackupDir);
        }
        catch (Exception exception)
        {
            // Rollback hoàn nguyên dữ liệu từ .bak nếu có bất kỳ sự cố nào xảy ra
            SqliteConnection.ClearAllPools();

            if (dbSwapped && File.Exists(dbBackupPath))
            {
                TryDeleteFile(_databasePath);
                TryMoveFile(dbBackupPath, _databasePath);
            }

            if (vaultSwapped && Directory.Exists(vaultBackupDir))
            {
                TryDeleteDirectory(normalizedVaultRoot);
                TryMoveDirectory(vaultBackupDir, normalizedVaultRoot);
            }

            if (exception is BusinessRuleException or OperationCanceledException)
            {
                throw;
            }

            throw new BusinessRuleException(
                DomainErrorCode.FileStorageError,
                $"Khôi phục bản sao lưu thất bại (đã hoàn nguyên dữ liệu cũ): {exception.Message}");
        }
        finally
        {
            TryDeleteDirectory(tempExtractDir);
        }

        await Task.CompletedTask;
    }

    private static (string SchemaVersion, int WalletCount, int TransactionCount, int DocumentCount, int TaskCount)
        ReadDatabaseStats(string sqliteFilePath)
    {
        using var connection = new SqliteConnection($"Data Source={sqliteFilePath};Mode=ReadOnly;Pooling=False");
        connection.Open();

        var schemaVersion = "unknown";
        if (TableExists(connection, "__EFMigrationsHistory"))
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId DESC LIMIT 1;";
            if (cmd.ExecuteScalar() is string latestMigration && !string.IsNullOrWhiteSpace(latestMigration))
            {
                schemaVersion = latestMigration;
            }
        }

        var wallets = CountRows(connection, "SELECT COUNT(*) FROM Wallets;");
        var transactions = CountRows(connection, "SELECT COUNT(*) FROM Transactions WHERE IsDeleted = 0;");
        var documents = CountRows(connection, "SELECT COUNT(*) FROM VaultDocuments WHERE Status != 4;");
        var tasks = CountRows(connection, "SELECT COUNT(*) FROM ScheduleTasks WHERE IsDeleted = 0;");

        return (schemaVersion, wallets, transactions, documents, tasks);
    }

    private static bool TableExists(SqliteConnection connection, string tableName)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name;";
        cmd.Parameters.AddWithValue("$name", tableName);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    private static int CountRows(SqliteConnection connection, string sql)
    {
        try
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        catch (SqliteException)
        {
            return 0;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryMoveFile(string source, string destination)
    {
        try
        {
            if (File.Exists(source))
            {
                File.Move(source, destination, overwrite: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryMoveDirectory(string source, string destination)
    {
        try
        {
            if (Directory.Exists(source))
            {
                Directory.Move(source, destination);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
