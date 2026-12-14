using NetTopologySuite.Geometries;

namespace SolarRoof.Api.Entities;

public class RoofSimulation
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int SectorId { get; set; }
    public string? BuildingLabel { get; set; }
    public Polygon RoofPolygon { get; set; } = null!;

    public double UsableAreaSqm { get; set; }
    public string Orientation { get; set; } = "S";
    public int TiltDegrees { get; set; } = 30;
    public double InstalledPowerKwp { get; set; }
    public double AnnualProductionKwh { get; set; }
    public double EstimatedCostRon { get; set; }
    public double PaybackYears { get; set; }
    public double Co2SavedKg { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
