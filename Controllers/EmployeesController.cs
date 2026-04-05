using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;
using TimeKeeper.Models;

namespace TimeKeeper.Controllers;

[Authorize(Roles = "Admin")]
public class EmployeesController : Controller
{
    private readonly TimeKeeperDbContext _db;

    public EmployeesController(TimeKeeperDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var employees = await _db.Employees
            .Include(e => e.TimeEntries)
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .ToListAsync();
        return View(employees);
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Employee employee)
    {
        if (!ModelState.IsValid) return View(employee);
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"{employee.FullName} added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee == null) return NotFound();
        return View(employee);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Employee employee)
    {
        if (id != employee.Id) return BadRequest();
        if (!ModelState.IsValid) return View(employee);

        _db.Update(employee);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Employee updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee == null) return NotFound();
        return View(employee);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var employee = await _db.Employees.FindAsync(id);
        if (employee != null)
        {
            _db.Employees.Remove(employee);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Employee deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await _db.Employees
            .Include(e => e.TimeEntries.OrderByDescending(t => t.ClockIn))
            .FirstOrDefaultAsync(e => e.Id == id);
        if (employee == null) return NotFound();
        return View(employee);
    }
}
