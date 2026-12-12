using FluentValidation;

namespace PersonalWorkspace.Application.Backup.Queries.InspectBackup;

public sealed class InspectBackupQueryValidator : AbstractValidator<InspectBackupQuery>
{
    public InspectBackupQueryValidator()
    {
        RuleFor(x => x.ZipFilePath)
            .NotEmpty().WithMessage("Đường dẫn file sao lưu không được để trống.")
            .Must(path => Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase))
            .WithMessage("File sao lưu bắt buộc phải có định dạng .zip.")
            .Must(File.Exists)
            .WithMessage("Không tìm thấy file sao lưu tại đường dẫn đã chọn.");
    }
}