using Microsoft.EntityFrameworkCore;
using CalendarApi.Models;

namespace CalendarApi.Data;

public class AppDbContext : DbContext
{
    public DbSet<CalendarEvent> Events => Set<CalendarEvent>();
    public DbSet<User> Users => Set<User>();

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }
}
