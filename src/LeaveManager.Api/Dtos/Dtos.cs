using System.ComponentModel.DataAnnotations;
using LeaveManager.Models;

namespace LeaveManager.Dtos;

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RegisterRequest
{
    [Required, StringLength(80, MinimumLength = 2)] public string Name { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, StringLength(100, MinimumLength = 8)] public string Password { get; set; } = string.Empty;
}

public record AuthResponse(int Id, string Token, string Name, string Email, string Role, DateTime ExpiresAt);

public class CreateLeaveRequest
{
    public LeaveType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    [Required, StringLength(300, MinimumLength = 3)] public string Reason { get; set; } = string.Empty;
}

public class ReviewLeaveRequest
{
    public bool Approve { get; set; }
    [StringLength(300)] public string? Note { get; set; }
}

public record LeaveDto(
    int Id, int UserId, string EmployeeName, string Type, DateOnly StartDate, DateOnly EndDate,
    int Days, string Reason, string Status, string? ReviewNote, DateTime CreatedAt, DateTime? ReviewedAt);

public record SummaryDto(
    string Name, string Role, int AnnualBalance, int Pending, int Approved, int Rejected,
    int DaysTakenThisYear);
