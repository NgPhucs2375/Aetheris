using FluentValidation;

namespace PersonalWorkspace.Application.Backup.Commands.RestoreBackup;

public sealed class RestoreBackupCommandValidator : AbstractValidator<RestoreBackupCommand>
{
    public RestoreBackupCommandValidator()
    {
        RuleFor(x => x.ZipFilePath)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Đường dẫn file sao lưu không được để trống.")
            .Must(path => Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            .WithMessage("File sao lưu bắt buộc phải có định dạng .zip.")
            .Must(File.Exists)
            .WithMessage("Không tìm thấy file sao lưu tại đường dẫn đã chọn.")
            .Must(path => new FileInfo(path).Length > 0)
            .WithMessage("File sao lưu đang bị rỗng (0 byte), không thể phục hồi.");
    }
}