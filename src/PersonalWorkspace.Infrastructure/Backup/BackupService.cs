using System.IO.Compression;
using Microsoft.Data.Sqlite;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Infrastructure.Backup;

public sealed class BackupService : IBackupService
{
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

            using var archive = ZipFile.Open(target, ZipArchiveMode.Create);
            archive.CreateEntryFromFile(tempDatabase, "workspace.db");

            if (Directory.Exists(vaultRootPath))
            {
                foreach (var file in Directory.EnumerateFiles(vaultRootPath, "*.vault"))
                {
                    archive.CreateEntryFromFile(file, $"vault/{Path.GetFileName(file)}");
                }
            }

            return target;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SqliteException)
        {
            throw new InvalidOperationException($"Không tạo được bản sao lưu: {exception.Message}");
        }
        finally
        {
            try
            {
                File.Delete(tempDatabase);
            }
            catch (IOException)
            {
                // Temp copy is cleaned up on next run if still locked.
            }
        }
    }
}
