namespace CalendarApi.Models;

public class User
{
    public int Id { get; set; }
    public string FirebaseUid { get; set; } = null!;  // Firebase UID
    public string Email { get; set; } = null!;
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
