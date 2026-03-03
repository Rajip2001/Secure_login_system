public class User
{
    public int Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public int FailedAttempts { get; set; }
    public bool IsLocked { get; set; }
    public bool IsAdmin { get; set; } 
}