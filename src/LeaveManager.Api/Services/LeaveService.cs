using LeaveManager.Data;
using LeaveManager.Dtos;
using LeaveManager.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveManager.Services;

public class LeaveService
{
    private readonly LeaveContext _db;

    public LeaveService(LeaveContext db) => _db = db;

    public async Task<(LeaveDto? Leave, string? Error)> CreateAsync(int userId, CreateLeaveRequest req)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null) return (null, "User not found.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var error = LeaveRules.Validate(req.Type, req.StartDate, req.EndDate, today, user.AnnualBalance);
        if (error != null) return (null, error);

        // Pending and approved requests both block the dates.
        var mine = await _db.LeaveRequests
            .Where(r => r.UserId == userId && (r.Status == LeaveStatus.Pending || r.Status == LeaveStatus.Approved))
            .ToListAsync();
        if (mine.Any(r => LeaveRules.Overlaps(r.StartDate, r.EndDate, req.StartDate, req.EndDate)))
            return (null, "These dates overlap with another pending or approved request.");

        var leave = new LeaveRequest
        {
            UserId = userId,
            Type = req.Type,
            StartDate = req.StartDate,
            EndDate = req.EndDate,
            Days = LeaveRules.CountWorkingDays(req.StartDate, req.EndDate),
            Reason = req.Reason.Trim(),
            Status = LeaveStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        _db.LeaveRequests.Add(leave);
        await _db.SaveChangesAsync();
        leave.User = user;
        return (ToDto(leave), null);
    }

    public async Task<List<LeaveDto>> ForUserAsync(int userId)
    {
        var rows = await _db.LeaveRequests.AsNoTracking().Include(r => r.User)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.StartDate).ToListAsync();
        return rows.Select(ToDto).ToList();
    }

    public async Task<List<LeaveDto>> AllAsync(LeaveStatus? status)
    {
        var query = _db.LeaveRequests.AsNoTracking().Include(r => r.User).AsQueryable();
        if (status.HasValue) query = query.Where(r => r.Status == status);
        var rows = await query.OrderBy(r => r.Status).ThenBy(r => r.StartDate).ToListAsync();
        return rows.Select(ToDto).ToList();
    }

    public async Task<(LeaveDto? Leave, string? Error)> ReviewAsync(int id, int managerId, ReviewLeaveRequest req)
    {
        var leave = await _db.LeaveRequests.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == id);
        if (leave == null) return (null, "not_found");
        if (leave.Status != LeaveStatus.Pending) return (null, $"This request is already {leave.Status}.");
        if (leave.UserId == managerId) return (null, "You cannot review your own request.");

        if (req.Approve)
        {
            if (leave.Type == LeaveType.Annual)
            {
                if (leave.User!.AnnualBalance < leave.Days)
                    return (null, "The employee no longer has enough annual leave.");
                leave.User.AnnualBalance -= leave.Days;
            }
            leave.Status = LeaveStatus.Approved;
        }
        else
        {
            leave.Status = LeaveStatus.Rejected;
        }

        leave.ReviewedById = managerId;
        leave.ReviewNote = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();
        leave.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return (ToDto(leave), null);
    }

    public async Task<(LeaveDto? Leave, string? Error)> CancelAsync(int id, int userId)
    {
        var leave = await _db.LeaveRequests.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (leave == null) return (null, "not_found");

        if (leave.Status == LeaveStatus.Approved && leave.Type == LeaveType.Annual)
        {
            // Give the days back, but only if the leave has not started yet.
            if (leave.StartDate <= DateOnly.FromDateTime(DateTime.UtcNow))
                return (null, "Leave that has already started cannot be cancelled.");
            leave.User!.AnnualBalance += leave.Days;
        }
        else if (leave.Status != LeaveStatus.Pending && leave.Status != LeaveStatus.Approved)
        {
            return (null, $"A {leave.Status} request cannot be cancelled.");
        }

        leave.Status = LeaveStatus.Cancelled;
        await _db.SaveChangesAsync();
        return (ToDto(leave), null);
    }

    public async Task<SummaryDto?> SummaryAsync(int userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return null;

        var year = DateTime.UtcNow.Year;
        var mine = await _db.LeaveRequests.AsNoTracking().Where(r => r.UserId == userId).ToListAsync();
        var taken = mine.Where(r => r.Status == LeaveStatus.Approved && r.StartDate.Year == year).Sum(r => r.Days);

        return new SummaryDto(
            user.Name, user.Role.ToString(), user.AnnualBalance,
            mine.Count(r => r.Status == LeaveStatus.Pending),
            mine.Count(r => r.Status == LeaveStatus.Approved),
            mine.Count(r => r.Status == LeaveStatus.Rejected),
            taken);
    }

    private static LeaveDto ToDto(LeaveRequest r) => new(
        r.Id, r.UserId, r.User?.Name ?? string.Empty, r.Type.ToString(), r.StartDate, r.EndDate,
        r.Days, r.Reason, r.Status.ToString(), r.ReviewNote, r.CreatedAt, r.ReviewedAt);
}
