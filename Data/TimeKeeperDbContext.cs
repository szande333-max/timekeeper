using Microsoft.EntityFrameworkCore;
using TimeKeeper.Models;

namespace TimeKeeper.Data;

public class TimeKeeperDbContext : DbContext
{
    public TimeKeeperDbContext(DbContextOptions<TimeKeeperDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(e =>
        {
            e.HasIndex(x => new { x.FirstName, x.LastName });
        });

        modelBuilder.Entity<TimeEntry>(e =>
        {
            e.HasOne(t => t.Employee)
             .WithMany(emp => emp.TimeEntries)
             .HasForeignKey(t => t.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(t => t.ClockIn);
        });

        modelBuilder.Entity<AppUser>(e =>
        {
            e.HasIndex(u => u.Username).IsUnique();
        });
    }
}
