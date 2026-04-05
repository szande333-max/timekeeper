using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeKeeper.Data;
using TimeKeeper.Models;

namespace TimeKeeper.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly TimeKeeperDbContext _db;
    private readonly PasswordHasher<AppUser> _hasher = new();

    public UsersController(TimeKeeperDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var users = await _db.AppUsers.OrderBy(u => u.Username).ToListAsync();
        return View(users);
    }

    public IActionResult Create() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string username, string password, string role)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ViewBag.Error = "Username and password are required.";
            return View();
        }

        if (await _db.AppUsers.AnyAsync(u => u.Username == username.Trim()))
        {
            ViewBag.Error = "Username already exists.";
            return View();
        }

        var user = new AppUser { Username = username.Trim(), Role = role ?? "Employee" };
        user.PasswordHash = _hasher.HashPassword(user, password);
        _db.AppUsers.Add(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"User '{user.Username}' created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();
        return View(user);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string username, string role, string? newPassword)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(username))
        {
            ViewBag.Error = "Username is required.";
            return View(user);
        }

        // Check username not taken by someone else
        if (await _db.AppUsers.AnyAsync(u => u.Username == username.Trim() && u.Id != id))
        {
            ViewBag.Error = "Username already taken by another user.";
            return View(user);
        }

        // Prevent removing the last admin
        if (user.Role == "Admin" && role != "Admin")
        {
            var adminCount = await _db.AppUsers.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1)
            {
                ViewBag.Error = "Cannot remove the last admin account.";
                return View(user);
            }
        }

        user.Username = username.Trim();
        user.Role = role ?? "Employee";

        if (!string.IsNullOrWhiteSpace(newPassword))
            user.PasswordHash = _hasher.HashPassword(user, newPassword);

        await _db.SaveChangesAsync();
        TempData["Success"] = $"User '{user.Username}' updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();

        // Prevent deleting the last admin
        if (user.Role == "Admin")
        {
            var adminCount = await _db.AppUsers.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1)
            {
                TempData["Error"] = "Cannot delete the last admin account.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Prevent deleting your own account
        if (user.Username == User.Identity!.Name)
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Index));
        }

        _db.AppUsers.Remove(user);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"User '{user.Username}' deleted.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string newPassword)
    {
        var user = await _db.AppUsers.FindAsync(id);
        if (user == null) return NotFound();

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
        {
            TempData["Error"] = "Password must be at least 6 characters.";
            return RedirectToAction(nameof(Index));
        }

        user.PasswordHash = _hasher.HashPassword(user, newPassword);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Password reset for '{user.Username}'.";
        return RedirectToAction(nameof(Index));
    }
}
