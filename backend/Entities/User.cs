namespace SolarRoof.Api.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "User"; // "User" sau "Admin"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<RoofSimulation> Simulations { get; set; } = new List<RoofSimulation>();
}
