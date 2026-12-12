namespace PersonalWorkspace.Application.Common;

internal static class TaskTagNormalizerHepler
{
    public static string? Normalize(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return null;
        }

        var normalized = string.Join(
            ',',
            tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase));

        return normalized.Length == 0 ? null : normalized;
    }
}