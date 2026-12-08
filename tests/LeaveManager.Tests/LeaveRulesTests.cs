using LeaveManager.Models;
using LeaveManager.Services;
using Xunit;

namespace LeaveManager.Tests;

public class LeaveRulesTests
{
    // 2026-12-07 is a Monday.
    private static readonly DateOnly Monday = new(2026, 12, 7);

    [Fact]
    public void Working_days_skip_weekends()
    {
        Assert.Equal(5, LeaveRules.CountWorkingDays(Monday, Monday.AddDays(4)));
        Assert.Equal(6, LeaveRules.CountWorkingDays(Monday, Monday.AddDays(7)));
        Assert.Equal(0, LeaveRules.CountWorkingDays(Monday.AddDays(5), Monday.AddDays(6)));
    }

    [Fact]
    public void Overlap_detects_shared_days()
    {
        Assert.True(LeaveRules.Overlaps(Monday, Monday.AddDays(2), Monday.AddDays(2), Monday.AddDays(4)));
        Assert.False(LeaveRules.Overlaps(Monday, Monday.AddDays(1), Monday.AddDays(2), Monday.AddDays(4)));
    }

    [Fact]
    public void Past_dates_are_rejected()
    {
        var error = LeaveRules.Validate(LeaveType.Casual, Monday.AddDays(-1), Monday, Monday, 10);
        Assert.NotNull(error);
    }

    [Fact]
    public void End_before_start_is_rejected()
    {
        Assert.NotNull(LeaveRules.Validate(LeaveType.Casual, Monday.AddDays(2), Monday, Monday, 10));
    }

    [Fact]
    public void Annual_leave_cannot_exceed_balance_but_sick_leave_can()
    {
        var end = Monday.AddDays(4);
        Assert.NotNull(LeaveRules.Validate(LeaveType.Annual, Monday, end, Monday, 3));
        Assert.Null(LeaveRules.Validate(LeaveType.Sick, Monday, end, Monday, 3));
    }

    [Fact]
    public void Password_hash_verifies_only_the_right_password()
    {
        var hash = PasswordHasher.Hash("Secret@123");
        Assert.True(PasswordHasher.Verify("Secret@123", hash));
        Assert.False(PasswordHasher.Verify("secret@123", hash));
    }
}
