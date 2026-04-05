using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;
using TimeKeeper.Models;

namespace TimeKeeper.Controllers;

[Authorize(Roles = "Admin")]
public class TimeEntriesController : Controller
{
    private readonly TimeKeeperDbContext _db;

    public TimeEntriesController(TimeKeeperDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? employeeId, DateTime? date)
    {
        var query = _db.TimeEntries.Include(t => t.Employee).AsQueryable();

        if (employeeId.HasValue)
            query = query.Where(t => t.EmployeeId == employeeId.Value);

        if (date.HasValue)
            query = query.Where(t => t.ClockIn.Date == date.Value.Date);

        var entries = await query.OrderByDescending(t => t.ClockIn).ToListAsync();

        ViewBag.Employees = new SelectList(
            await _db.Employees.OrderBy(e => e.LastName).ToListAsync(),
            "Id", "FullName", employeeId);
        ViewBag.SelectedEmployee = employeeId;
        ViewBag.SelectedDate = date?.ToString("yyyy-MM-dd");

        return View(entries);
    }

    // Clock In page
    public async Task<IActionResult> ClockIn()
    {
        ViewBag.Employees = new SelectList(
            await _db.Employees.OrderBy(e => e.LastName).ToListAsync(),
            "Id", "FullName");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockIn(int employeeId, string? notes)
    {
        var employee = await _db.Employees.FindAsync(employeeId);
        if (employee == null) return NotFound();

        // Check if already clocked in
        var open = await _db.TimeEntries
            .FirstOrDefaultAsync(t => t.EmployeeId == employeeId && t.ClockOut == null);
        if (open != null)
        {
            TempData["Error"] = $"{employee.FullName} is already clocked in (since {open.ClockIn:g}).";
            return RedirectToAction(nameof(ClockIn));
        }

        var entry = new TimeEntry
        {
            EmployeeId = employeeId,
            ClockIn = DateTime.Now,
            Notes = notes
        };
        _db.TimeEntries.Add(entry);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{employee.FullName} clocked in at {entry.ClockIn:t}.";
        return RedirectToAction("Index", "Dashboard");
    }

    // Clock Out page
    public async Task<IActionResult> ClockOut()
    {
        var openEntries = await _db.TimeEntries
            .Include(t => t.Employee)
            .Where(t => t.ClockOut == null)
            .OrderBy(t => t.Employee!.LastName)
            .ToListAsync();
        return View(openEntries);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockOut(int entryId, string? notes)
    {
        var entry = await _db.TimeEntries.Include(t => t.Employee).FirstOrDefaultAsync(t => t.Id == entryId);
        if (entry == null) return NotFound();

        entry.ClockOut = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(notes))
            entry.Notes = notes;

        await _db.SaveChangesAsync();

        TempData["Success"] = $"{entry.Employee!.FullName} clocked out at {entry.ClockOut:t}. Duration: {entry.DurationDisplay}.";
        return RedirectToAction("Index", "Dashboard");
    }

    public async Task<IActionResult> Edit(int id)
    {
        var entry = await _db.TimeEntries.Include(t => t.Employee).FirstOrDefaultAsync(t => t.Id == id);
        if (entry == null) return NotFound();

        ViewBag.Employees = new SelectList(
            await _db.Employees.OrderBy(e => e.LastName).ToListAsync(),
            "Id", "FullName", entry.EmployeeId);
        return View(entry);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TimeEntry entry)
    {
        if (id != entry.Id) return BadRequest();
        ModelState.Remove("Employee");

        if (entry.ClockOut.HasValue && entry.ClockOut <= entry.ClockIn)
            ModelState.AddModelError("ClockOut", "Clock out must be after clock in.");

        if (!ModelState.IsValid)
        {
            ViewBag.Employees = new SelectList(
                await _db.Employees.OrderBy(e => e.LastName).ToListAsync(),
                "Id", "FullName", entry.EmployeeId);
            return View(entry);
        }

        _db.Update(entry);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Time entry updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var entry = await _db.TimeEntries.FindAsync(id);
        if (entry != null)
        {
            _db.TimeEntries.Remove(entry);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Time entry deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

}
