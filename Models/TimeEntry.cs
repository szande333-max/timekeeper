using System.ComponentModel.DataAnnotations;

namespace TimeKeeper.Models;

public class TimeEntry
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Employee")]
    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    [Required]
    [Display(Name = "Clock In")]
    public DateTime ClockIn { get; set; }

    [Display(Name = "Clock Out")]
    public DateTime? ClockOut { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Display(Name = "Duration")]
    public TimeSpan? Duration => ClockOut.HasValue ? ClockOut.Value - ClockIn : null;

    [Display(Name = "Duration")]
    public string DurationDisplay
    {
        get
        {
            if (!ClockOut.HasValue) return "In Progress";
            var d = ClockOut.Value - ClockIn;
            return $"{(int)d.TotalHours}h {d.Minutes}m";
        }
    }

    public bool IsOpen => !ClockOut.HasValue;

    [Display(Name = "Photo")]
    public byte[]? Photo { get; set; }

    public string? PhotoBase64 => Photo != null ? Convert.ToBase64String(Photo) : null;
}
