using System.Globalization;

namespace ScriptManager.Core.Models;

/// <summary>
/// Parses the user-entered queue timeout (minutes). Only valid values are accepted: null/empty
/// input means "no limit"; otherwise a positive integer up to one week is required.
/// </summary>
public static class QueueTimeout
{
    public const int MaxMinutes = 10080;

    /// <returns>True when <paramref name="minutes"/> is usable (null = no limit).</returns>
    public static bool IsValid(int? minutes) => minutes is null || (minutes > 0 && minutes <= MaxMinutes);

    public static bool TryParseMinutes(string? input, out int? minutes, out string? error)
    {
        minutes = null;
        error = null;
        if (string.IsNullOrWhiteSpace(input))
            return true;

        if (!int.TryParse(input.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            error = "请输入整数分钟数，或留空表示不限时。";
            return false;
        }

        if (value <= 0 || value > MaxMinutes)
        {
            error = $"超时必须是 1 到 {MaxMinutes} 之间的分钟数，或留空表示不限时。";
            return false;
        }

        minutes = value;
        return true;
    }
}
