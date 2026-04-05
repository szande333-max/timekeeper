using System.ComponentModel.DataAnnotations;

namespace TimeKeeper.Models;

public class AppUser
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Role { get; set; } = "Employee"; // "Admin" or "Employee"
}
