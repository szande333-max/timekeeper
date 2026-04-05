using System.ComponentModel.DataAnnotations;

namespace TimeKeeper.Models;

public class Employee
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Barcode ID")]
    public string? BarcodeId { get; set; }

    [Display(Name = "Employee")]
    public string FullName => $"{FirstName} {LastName}";

    public ICollection<TimeEntry> TimeEntries { get; set; } = new List<TimeEntry>();
}
