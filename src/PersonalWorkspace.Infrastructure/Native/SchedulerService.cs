using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using PersonalWorkspace.Application.Common.Interfaces;
using PersonalWorkspace.Application.Common.Models;
using PersonalWorkspace.Domain.Enums.Exceptions;
using PersonalWorkspace.Domain.Exceptions;

namespace PersonalWorkspace.Infrastructure.Native;

public sealed class SchedulerService : ISchedulerService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ScheduleSolverResult Solve(ScheduleSolverRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var schedulableTasks = request.Tasks
            .Where(t => t.FixedStartUtc is null || t.FixedEndUtc is null)
            .Select(t => new RustTaskInput(
                Id: t.TaskId.ToString(),
                EstimatedMinutes: t.EstimatedMinutes,
                Priority: (int)t.Priority,
                DeadlineMs: t.DueDateUtc.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(t.DueDateUtc.Value, DateTimeKind.Utc)).ToUnixTimeMilliseconds()
                    : null))
            .ToList();

        if (schedulableTasks.Count == 0)
        {
            return new ScheduleSolverResult(true, [], [], null);
        }

        var fixedIntervals = request.Tasks
            .Where(t => t.FixedStartUtc.HasValue && t.FixedEndUtc.HasValue)
            .Select(t => (
                StartUtc: DateTime.SpecifyKind(t.FixedStartUtc!.Value, DateTimeKind.Utc),
                EndUtc: DateTime.SpecifyKind(t.FixedEndUtc!.Value, DateTimeKind.Utc)))
            .Where(x => x.EndUtc > x.StartUtc)
            .OrderBy(x => x.StartUtc)
            .ToList();

        var freeBlocks = BuildFreeBlocks(
            request.WorkHours,
            fixedIntervals,
            DateTime.SpecifyKind(request.RangeStartUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(request.RangeEndUtc, DateTimeKind.Utc));

        if (freeBlocks.Count == 0)
        {
            var allIds = schedulableTasks.Select(t => Guid.Parse(t.Id)).ToList();
            return new ScheduleSolverResult(
                false,
                [],
                allIds,
                "Không còn khung giờ làm việc trống nào trong khoảng thời gian đã chọn.");
        }

        var payload = new RustScheduleRequest(schedulableTasks, freeBlocks);
        var inputBytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);

        var pointer = NativeMethods.personal_core_schedule_json(inputBytes, (nuint)inputBytes.Length);
        if (pointer == IntPtr.Zero)
        {
            throw new BusinessRuleException(
                DomainErrorCode.InvalidScheduleRange,
                "Bộ giải lập lịch Rust trả về dữ liệu không hợp lệ.");
        }

        string resultJson;
        try
        {
            resultJson = Marshal.PtrToStringUTF8(pointer)
                         ?? throw new BusinessRuleException(
                             DomainErrorCode.InvalidScheduleRange,
                             "Bộ giải lập lịch Rust trả về chuỗi rỗng.");
        }
        finally
        {
            NativeMethods.personal_core_free_string(pointer);
        }

        var rustResult = JsonSerializer.Deserialize<RustScheduleResult>(resultJson, JsonOptions)
                         ?? throw new BusinessRuleException(
                             DomainErrorCode.InvalidScheduleRange,
                             "Không thể đọc kết quả từ bộ giải lập lịch Rust.");

        var assignments = new List<ScheduledSlotAssignment>(rustResult.Assignments.Count);
        foreach (var item in rustResult.Assignments)
        {
            if (Guid.TryParse(item.TaskId, out var taskId))
            {
                assignments.Add(new ScheduledSlotAssignment(
                    taskId,
                    DateTimeOffset.FromUnixTimeMilliseconds(item.StartMs).UtcDateTime,
                    DateTimeOffset.FromUnixTimeMilliseconds(item.EndMs).UtcDateTime));
            }
        }

        var unassignedIds = new List<Guid>(rustResult.Unassigned.Count);
        foreach (var rawId in rustResult.Unassigned)
        {
            if (Guid.TryParse(rawId, out var taskId))
            {
                unassignedIds.Add(taskId);
            }
        }

        var warning = unassignedIds.Count > 0
            ? $"Còn {unassignedIds.Count} công việc chưa đủ quỹ thời gian để xếp lịch."
            : null;

        return new ScheduleSolverResult(
            unassignedIds.Count == 0,
            assignments,
            unassignedIds,
            warning);
    }

    private static List<RustBlockInput> BuildFreeBlocks(
        IReadOnlyList<WorkHourSlot> workHours,
        IReadOnlyList<(DateTime StartUtc, DateTime EndUtc)> busyUtc,
        DateTime rangeStartUtc,
        DateTime rangeEndUtc)
    {
        var blocks = new List<RustBlockInput>();
        if (rangeEndUtc <= rangeStartUtc)
        {
            return blocks;
        }

        var startLocalDate = rangeStartUtc.ToLocalTime().Date;
        var endLocalDate = rangeEndUtc.ToLocalTime().Date;
        var totalDays = Math.Clamp((int)(endLocalDate - startLocalDate).TotalDays + 1, 1, 60);

        for (var day = 0; day < totalDays; day++)
        {
            var localDate = startLocalDate.AddDays(day);

            foreach (var slot in workHours)
            {
                if (!TimeSpan.TryParse(slot.Start, out var startTime)
                    || !TimeSpan.TryParse(slot.End, out var endTime)
                    || endTime <= startTime)
                {
                    continue;
                }

                var periodStartUtc = DateTime.SpecifyKind(localDate + startTime, DateTimeKind.Local).ToUniversalTime();
                var periodEndUtc = DateTime.SpecifyKind(localDate + endTime, DateTimeKind.Local).ToUniversalTime();

                if (periodStartUtc < rangeStartUtc)
                {
                    periodStartUtc = rangeStartUtc;
                }

                if (periodEndUtc > rangeEndUtc)
                {
                    periodEndUtc = rangeEndUtc;
                }

                if (periodEndUtc <= periodStartUtc)
                {
                    continue;
                }

                var cursor = periodStartUtc;
                foreach (var busy in busyUtc)
                {
                    if (busy.EndUtc <= cursor)
                    {
                        continue;
                    }

                    if (busy.StartUtc >= periodEndUtc)
                    {
                        break;
                    }

                    if (busy.StartUtc > cursor)
                    {
                        AddBlock(blocks, day, cursor, busy.StartUtc);
                    }

                    if (busy.EndUtc > cursor)
                    {
                        cursor = busy.EndUtc;
                    }
                }

                if (cursor < periodEndUtc)
                {
                    AddBlock(blocks, day, cursor, periodEndUtc);
                }
            }
        }

        return blocks;
    }

    private static void AddBlock(List<RustBlockInput> blocks, int day, DateTime startUtc, DateTime endUtc)
    {
        if ((endUtc - startUtc).TotalMinutes < 1)
        {
            return;
        }

        blocks.Add(new RustBlockInput(
            $"d{day}-b{blocks.Count}",
            new DateTimeOffset(startUtc).ToUnixTimeMilliseconds(),
            new DateTimeOffset(endUtc).ToUnixTimeMilliseconds()));
    }

    private sealed record RustScheduleRequest(
        [property: JsonPropertyName("tasks")] IReadOnlyList<RustTaskInput> Tasks,
        [property: JsonPropertyName("blocks")] IReadOnlyList<RustBlockInput> Blocks);

    private sealed record RustTaskInput(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("estimated_minutes")] int EstimatedMinutes,
        [property: JsonPropertyName("priority")] int Priority,
        [property: JsonPropertyName("deadline_ms")] long? DeadlineMs);

    private sealed record RustBlockInput(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("start_ms")] long StartMs,
        [property: JsonPropertyName("end_ms")] long EndMs);

    private sealed record RustAssignmentOutput(
        [property: JsonPropertyName("task_id")] string TaskId,
        [property: JsonPropertyName("block_id")] string BlockId,
        [property: JsonPropertyName("start_ms")] long StartMs,
        [property: JsonPropertyName("end_ms")] long EndMs);

    private sealed record RustScheduleResult(
        [property: JsonPropertyName("assignments")] List<RustAssignmentOutput> Assignments,
        [property: JsonPropertyName("unassigned")] List<string> Unassigned);
}