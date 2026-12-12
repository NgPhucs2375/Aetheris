using FluentValidation;
using MediatR;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Domain.Entities;
using PersonalWorkspace.Domain.Enums;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Application.Templates.Commands.CreateTemplate;

public sealed record CreateTemplateCommand(
    string Name,
    TransactionType Type,
    Guid WalletId,
    Guid CategoryId,
    decimal Amount,
    string? Note,
    int DayOfMonth) : IRequest<Guid>;

public sealed class CreateTemplateCommandValidator : AbstractValidator<CreateTemplateCommand>
{
    public CreateTemplateCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Amount).GreaterThan(0);
        RuleFor(command => command.Note).MaximumLength(1000);
        RuleFor(command => command.DayOfMonth).InclusiveBetween(1, 28);
    }
}

public sealed class CreateTemplateCommandHandler : IRequestHandler<CreateTemplateCommand, Guid>
{
    private readonly IApplicationDbContext _context;

    public CreateTemplateCommandHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateTemplateCommand request, CancellationToken cancellationToken)
    {
        if (await _context.Wallets.FindAsync([request.WalletId], cancellationToken) is null)
        {
            throw new DomainException("Ví không tồn tại.");
        }

        var category = await _context.Categories.FindAsync([request.CategoryId], cancellationToken)
                       ?? throw new DomainException("Danh mục không tồn tại.");

        if (category.Type != request.Type)
        {
            throw new DomainException("Loại giao dịch không khớp với danh mục.");
        }

        var template = new LedgerTemplate
        {
            Name = request.Name.Trim(),
            Type = request.Type,
            WalletId = request.WalletId,
            CategoryId = request.CategoryId,
            Amount = request.Amount,
            Note = request.Note,
            DayOfMonth = request.DayOfMonth,
        };

        _context.LedgerTemplates.Add(template);
        await _context.SaveChangesAsync(cancellationToken);
        return template.Id;
    }
}
