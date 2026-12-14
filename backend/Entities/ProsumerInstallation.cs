using NetTopologySuite.Geometries;

namespace SolarRoof.Api.Entities;

public class ProsumerInstallation
{
    public int Id { get; set; }
    public int SubmittedByUserId { get; set; }
    public User SubmittedByUser { get; set; } = null!;

    public int? ReviewedByAdminId { get; set; }
    public User? ReviewedByAdmin { get; set; }

    public Point Location { get; set; } = null!;
    public double CapacityKwp { get; set; }
    public int InstallationYear { get; set; }
    public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
