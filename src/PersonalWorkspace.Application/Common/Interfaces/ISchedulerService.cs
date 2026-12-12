using PersonalWorkspace.Application.Common.Models;

namespace PersonalWorkspace.Application.Common.Interfaces;

public interface ISchedulerService
{
    ScheduleSolverResult Solve(ScheduleSolverRequest request);
}