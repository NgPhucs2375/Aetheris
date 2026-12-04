using System.Runtime.InteropServices;
using System.Text;
using PersonalWorkspace.Application.Common.Interfaces;

namespace PersonalWorkspace.Infrastructure.Native;

public sealed class SchedulerService : ISchedulerService
{
    public string ScheduleJson(string requestJson)
    {
        var input = Encoding.UTF8.GetBytes(requestJson);
        var pointer = NativeMethods.personal_core_schedule_json(input, (nuint)input.Length);

        if (pointer == IntPtr.Zero)
        {
            throw new InvalidOperationException("Native scheduler failed or returned invalid input.");
        }

        try
        {
            return Marshal.PtrToStringUTF8(pointer)
                   ?? throw new InvalidOperationException("Native scheduler returned an empty result.");
        }
        finally
        {
            NativeMethods.personal_core_free_string(pointer);
        }
    }
}
