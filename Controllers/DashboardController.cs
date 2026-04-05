using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;
using TimeKeeper.Models;

namespace TimeKeeper.Controllers;

[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly TimeKeeperDbContext _db;

    public DashboardController(TimeKeeperDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;

        ViewBag.TotalEmployees = await _db.Employees.CountAsync();
        ViewBag.ClockedInNow = await _db.TimeEntries.CountAsync(t => t.ClockOut == null);
        ViewBag.Entriestoday = await _db.TimeEntries.CountAsync(t => t.ClockIn.Date == today);

        var recentEntries = await _db.TimeEntries
            .Include(t => t.Employee)
            .OrderByDescending(t => t.ClockIn)
            .Take(10)
            .ToListAsync();

        return View(recentEntries);
    }
}
