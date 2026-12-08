using LeaveManager.Models;
using LeaveManager.Services;

namespace LeaveManager.Data;

public static class SeedData
{
    public static void Load(LeaveContext db)
    {
        if (db.Users.Any()) return;

        // Demo accounts. Change or remove these before using the app for anything real.
        var manager = new AppUser { Name = "Anita Rao", Email = "manager@demo.test", Role = Role.Manager, PasswordHash = PasswordHasher.Hash("Manager@123") };
        var ravi = new AppUser { Name = "Ravi Kumar", Email = "ravi@demo.test", Role = Role.Employee, PasswordHash = PasswordHasher.Hash("Employee@123"), AnnualBalance = 15 };
        var meena = new AppUser { Name = "Meena Shetty", Email = "meena@demo.test", Role = Role.Employee, PasswordHash = PasswordHasher.Hash("Employee@123") };
        db.Users.AddRange(manager, ravi, meena);
        db.SaveChanges();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var pastMonday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7) - 14);
        var nextMonday = today.AddDays(((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7 + 7);

        db.LeaveRequests.AddRange(
            new LeaveRequest
            {
                UserId = ravi.Id, Type = LeaveType.Annual, StartDate = nextMonday, EndDate = nextMonday.AddDays(4),
                Days = LeaveRules.CountWorkingDays(nextMonday, nextMonday.AddDays(4)), Reason = "Family wedding",
                Status = LeaveStatus.Pending, CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new LeaveRequest
            {
                UserId = meena.Id, Type = LeaveType.Sick, StartDate = nextMonday.AddDays(7), EndDate = nextMonday.AddDays(8),
                Days = LeaveRules.CountWorkingDays(nextMonday.AddDays(7), nextMonday.AddDays(8)), Reason = "Dental procedure",
                Status = LeaveStatus.Pending, CreatedAt = DateTime.UtcNow.AddHours(-5)
            },
            new LeaveRequest
            {
                UserId = ravi.Id, Type = LeaveType.Casual, StartDate = pastMonday, EndDate = pastMonday,
                Days = LeaveRules.CountWorkingDays(pastMonday, pastMonday), Reason = "Bank work",
                Status = LeaveStatus.Approved, ReviewedById = manager.Id, ReviewedAt = DateTime.UtcNow.AddDays(-31),
                CreatedAt = DateTime.UtcNow.AddDays(-32)
            });
        db.SaveChanges();
    }
}
