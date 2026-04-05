using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;

namespace TimeKeeper.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly TimeKeeperDbContext _db;

    public ReportsController(TimeKeeperDbContext db) => _db = db;

    public async Task<IActionResult> Daily(DateTime? from, DateTime? to)
    {
        var fromDate = from?.Date ?? DateTime.Today.AddDays(-6);
        var toDate = to?.Date ?? DateTime.Today;

        if (fromDate > toDate)
            toDate = fromDate;

        var entries = await _db.TimeEntries
            .Include(t => t.Employee)
            .Where(t => t.ClockIn.Date >= fromDate && t.ClockIn.Date <= toDate && t.ClockOut != null)
            .OrderBy(t => t.Employee!.LastName)
            .ThenBy(t => t.ClockIn)
            .ToListAsync();

        // Group by employee then by date
        var report = entries
            .GroupBy(t => t.Employee!)
            .Select(eg => new EmployeeDailyReport
            {
                EmployeeId = eg.Key.Id,
                EmployeeName = eg.Key.FullName,
                Department = eg.Key.Department,
                Days = eg
                    .GroupBy(t => t.ClockIn.Date)
                    .Select(dg => new DayReport
                    {
                        Date = dg.Key,
                        TotalMinutes = (int)dg.Sum(t => (t.ClockOut!.Value - t.ClockIn).TotalMinutes),
                        ShiftCount = dg.Count(),
                        FirstIn = dg.Min(t => t.ClockIn),
                        LastOut = dg.Max(t => t.ClockOut!.Value)
                    })
                    .OrderBy(d => d.Date)
                    .ToList()
            })
            .OrderBy(e => e.EmployeeName)
            .ToList();

        ViewBag.From = fromDate.ToString("yyyy-MM-dd");
        ViewBag.To = toDate.ToString("yyyy-MM-dd");
        ViewBag.FromDisplay = fromDate.ToString("MMM d, yyyy");
        ViewBag.ToDisplay = toDate.ToString("MMM d, yyyy");

        return View(report);
    }
}

public class EmployeeDailyReport
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public List<DayReport> Days { get; set; } = new();
    public int TotalMinutes => Days.Sum(d => d.TotalMinutes);
    public string TotalDisplay => $"{TotalMinutes / 60}h {TotalMinutes % 60}m";
}

public class DayReport
{
    public DateTime Date { get; set; }
    public int TotalMinutes { get; set; }
    public int ShiftCount { get; set; }
    public DateTime FirstIn { get; set; }
    public DateTime LastOut { get; set; }
    public string DurationDisplay => $"{TotalMinutes / 60}h {TotalMinutes % 60}m";
}
