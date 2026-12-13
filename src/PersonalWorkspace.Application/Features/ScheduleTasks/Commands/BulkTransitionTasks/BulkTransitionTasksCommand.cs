using MediatR;
using PersonalWorkspace.Application.ScheduleTasks.Commands.TransitionTask;

namespace PersonalWorkspace.Application.ScheduleTasks.Commands.BulkTransitionTasks;

public sealed record BulkTransitionTasksCommand(
    IReadOnlyList<Guid> TaskIds,
    string Action) : IRequest<int>;

public sealed class BulkTransitionTasksCommandHandler : IRequestHandler<BulkTransitionTasksCommand, int>
{
    private readonly IMediator _mediator;

    public BulkTransitionTasksCommandHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task<int> Handle(BulkTransitionTasksCommand request, CancellationToken cancellationToken)
    {
        var distinctIds = request.TaskIds.Distinct().ToList();

        foreach (var id in distinctIds)
        {
            await _mediator.Send(new TransitionTaskCommand(id, request.Action), cancellationToken);
        }

        return distinctIds.Count;
    }
}