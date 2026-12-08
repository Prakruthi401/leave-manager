using LeaveManager.Models;

namespace LeaveManager.Services;

// Pure functions for the leave rules, kept separate so they are easy to test.
public static class LeaveRules
{
    // Counts Monday to Friday between the two dates, both included.
    public static int CountWorkingDays(DateOnly start, DateOnly end)
    {
        if (end < start) return 0;
        var days = 0;
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday) days++;
        }
        return days;
    }

    public static bool Overlaps(DateOnly aStart, DateOnly aEnd, DateOnly bStart, DateOnly bEnd)
        => aStart <= bEnd && bStart <= aEnd;

    // Returns an error message, or null when the request is acceptable.
    public static string? Validate(LeaveType type, DateOnly start, DateOnly end, DateOnly today, int annualBalance)
    {
        if (end < start) return "The end date cannot be before the start date.";
        if (start < today) return "Leave cannot start in the past.";
        if ((end.DayNumber - start.DayNumber) > 60) return "A single request cannot be longer than 60 days.";

        var days = CountWorkingDays(start, end);
        if (days == 0) return "The selected dates only include weekends.";
        if (type == LeaveType.Annual && days > annualBalance)
            return $"Not enough annual leave. You asked for {days} day(s) and have {annualBalance}.";
        return null;
    }
}
