namespace CalendarApi.Models;

public class CalendarEvent
{
    public int Id { get; set; }
    public int UserId { get; set; }  // Link to user
    public User? User { get; set; }  // Navigation property
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool AllDay { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
