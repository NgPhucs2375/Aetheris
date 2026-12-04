namespace PersonalWorkspace.Application.Common.Interfaces;

public interface IBackupService
{
    string CreateSnapshot(string vaultRootPath);
}
