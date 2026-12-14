namespace SolarRoof.Api.Entities;

public class SystemParameter
{
    public int Id { get; set; }
    public int UpdatedByAdminId { get; set; }
    public User UpdatedByAdmin { get; set; } = null!;

    public double SolarIrradianceKwhM2 { get; set; } = 1350.0;
    public double ElectricityPriceRon { get; set; } = 1.30;
    public double CostPerKwpRon { get; set; } = 4500.0;
    public double PerformanceRatio { get; set; } = 0.82;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
