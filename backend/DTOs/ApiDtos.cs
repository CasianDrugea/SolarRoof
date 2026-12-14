namespace SolarRoof.Api.DTOs;

// 1. Autentificare (Register / Login)
public record RegisterRequest(string Email, string Password, string FullName);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string Token, int UserId, string Email, string FullName, string Role);

// 2. Simulări fotovoltaice pe acoperiș
public record CreateSimulationRequest(
    int SectorId,
    string? BuildingLabel,
    string Orientation,
    int TiltDegrees,
    double[][][] Coordinates // Coordonate GeoJSON Polygon: [ [ [lon, lat], ... ] ]
);

public record SimulationResultDto(
    int Id,
    int UserId,
    string UserName,
    int SectorId,
    string? BuildingLabel,
    double UsableAreaSqm,
    string Orientation,
    int TiltDegrees,
    double InstalledPowerKwp,
    double AnnualProductionKwh,
    double EstimatedCostRon,
    double PaybackYears,
    double Co2SavedKg,
    int NearbyProsumersCount,
    DateTime CreatedAt,
    double[][][] Coordinates
);

// 3. Raportare și validare prosumatori
public record CreateProsumerRequest(double Longitude, double Latitude, double CapacityKwp, int InstallationYear);
public record UpdateProsumerStatusRequest(string Status);

// 4. Parametri tehnico-economici (Admin)
public record UpdateParametersRequest(
    double SolarIrradianceKwhM2,
    double ElectricityPriceRon,
    double CostPerKwpRon,
    double PerformanceRatio
);
