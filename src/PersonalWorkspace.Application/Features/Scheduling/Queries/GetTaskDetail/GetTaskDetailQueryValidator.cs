// GetTaskDetailQueryValidator.cs
using FluentValidation;

namespace PersonalWorkspace.Application.Scheduling.Queries.GetTaskDetail;

public sealed class GetTaskDetailQueryValidator : AbstractValidator<GetTaskDetailQuery>
{
    public GetTaskDetailQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}