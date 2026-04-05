using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;
using TimeKeeper.Models;

namespace TimeKeeper.Controllers;

[Authorize]
public class ScanController : Controller
{
    private readonly TimeKeeperDbContext _db;

    public ScanController(TimeKeeperDbContext db) => _db = db;

    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string barcodeId, string? photoData)
    {
        if (string.IsNullOrWhiteSpace(barcodeId))
        {
            ViewBag.ScanError = "No barcode received.";
            return View();
        }

        var employee = await _db.Employees
            .FirstOrDefaultAsync(e => e.BarcodeId == barcodeId.Trim());

        if (employee == null)
        {
            ViewBag.ScanError = $"No employee found for barcode: {barcodeId.Trim()}";
            return View();
        }

        byte[]? photoBytes = null;
        if (!string.IsNullOrWhiteSpace(photoData))
        {
            try
            {
                var base64 = photoData.Contains(',') ? photoData.Split(',')[1] : photoData;
                photoBytes = Convert.FromBase64String(base64);
            }
            catch { /* ignore bad photo data */ }
        }

        var openEntry = await _db.TimeEntries
            .FirstOrDefaultAsync(t => t.EmployeeId == employee.Id && t.ClockOut == null);

        string action;
        if (openEntry == null)
        {
            _db.TimeEntries.Add(new TimeEntry
            {
                EmployeeId = employee.Id,
                ClockIn = DateTime.Now,
                Photo = photoBytes
            });
            action = "in";
        }
        else
        {
            openEntry.ClockOut = DateTime.Now;
            if (photoBytes != null)
                openEntry.Photo = photoBytes;
            action = "out";
        }

        await _db.SaveChangesAsync();

        ViewBag.ScanResult = new
        {
            Name = employee.FullName,
            Action = action,
            Time = DateTime.Now.ToString("hh:mm tt"),
            Duration = openEntry?.DurationDisplay,
            PhotoData = photoData
        };

        return View();
    }

    public async Task<IActionResult> Photo(int id)
    {
        var entry = await _db.TimeEntries.FindAsync(id);
        if (entry?.Photo == null) return NotFound();
        return File(entry.Photo, "image/jpeg");
    }
}
