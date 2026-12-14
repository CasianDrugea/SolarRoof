using System.Data;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using SolarRoof.Api.Data;
using SolarRoof.Api.Entities;

namespace SolarRoof.Api.Services;

public class SolarCalculationService
{
    private readonly AppDbContext _db;
    private static readonly GeometryFactory GeoFactory = new(new PrecisionModel(), 4326);

    public SolarCalculationService(AppDbContext db)
    {
        _db = db;
    }

    public Polygon BuildPolygonFromGeoJson(double[][][] coordinates)
    {
        if (coordinates == null || coordinates.Length == 0 || coordinates[0].Length < 3)
            throw new ArgumentException("Poligonul trebuie să conțină cel puțin 3 puncte.");

        var ring = coordinates[0];
        var pts = ring.Select(c => new Coordinate(c[0], c[1])).ToList();

        // Închidem inelul poligonului dacă primul și ultimul punct diferă
        if (!pts[0].Equals2D(pts[^1]))
            pts.Add(new Coordinate(pts[0].X, pts[0].Y));

        if (pts.Count < 4)
            throw new ArgumentException("Poligon invalid: sunt necesare minimum 3 vârfuri distincte.");

        var shell = GeoFactory.CreateLinearRing(pts.ToArray());
        var polygon = GeoFactory.CreatePolygon(shell);

        if (!polygon.IsValid)
            polygon = (Polygon)polygon.Buffer(0);

        polygon.SRID = 4326;
        return polygon;
    }

    public async Task<(double AreaSqm, int NearbyProsumers)> ComputeSpatialMetricsAsync(Polygon polygon)
    {
        var wkt = polygon.AsText();
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await conn.OpenAsync();

        double areaSqm;
        await using (var cmdArea = conn.CreateCommand())
        {
            cmdArea.CommandText = "SELECT COALESCE(ST_Area(ST_GeomFromText(@wkt, 4326)::geography), 0)";
            var p = cmdArea.CreateParameter();
            p.ParameterName = "@wkt";
            p.Value = wkt;
            cmdArea.Parameters.Add(p);
            areaSqm = Convert.ToDouble(await cmdArea.ExecuteScalarAsync());
        }

        int nearbyCount;
        await using (var cmdNearby = conn.CreateCommand())
        {
            cmdNearby.CommandText = @"
                SELECT COUNT(*)
                FROM ""ProsumerInstallations""
                WHERE ""Status"" = 'Approved'
                  AND ST_DWithin(""Location""::geography, ST_GeomFromText(@wkt, 4326)::geography, 500)";
            var p = cmdNearby.CreateParameter();
            p.ParameterName = "@wkt";
            p.Value = wkt;
            cmdNearby.Parameters.Add(p);
            nearbyCount = Convert.ToInt32(await cmdNearby.ExecuteScalarAsync());
        }

        return (Math.Round(areaSqm, 2), nearbyCount);
    }

    public async Task<(double PowerKwp, double AnnualKwh, double CostRon, double PaybackYears, double Co2Kg)> CalculateSolarPotentialAsync(
        double areaSqm, string orientation, int tiltDegrees)
    {
        var param = await _db.SystemParameters.OrderByDescending(p => p.Id).FirstOrDefaultAsync()
                    ?? new SystemParameter();

        double orientationFactor = orientation.ToUpperInvariant() switch
        {
            "S" => 1.00,
            "SE" or "SV" or "SW" => 0.95,
            "E" or "V" or "W" => 0.82,
            _ => 0.65
        };

        double tiltFactor = Math.Clamp(1.0 - Math.Abs(tiltDegrees - 32) * 0.004, 0.75, 1.0);
        double installedKwp = Math.Round(areaSqm * 0.18, 2);
        double annualKwh = Math.Round(installedKwp * param.SolarIrradianceKwhM2 * param.PerformanceRatio * orientationFactor * tiltFactor, 1);
        double costRon = Math.Round(installedKwp * param.CostPerKwpRon, 2);
        double annualSavingsRon = annualKwh * param.ElectricityPriceRon;
        double paybackYears = annualSavingsRon > 0 ? Math.Round(costRon / annualSavingsRon, 1) : 0;
        double co2SavedKg = Math.Round(annualKwh * 0.26, 1);

        return (installedKwp, annualKwh, costRon, paybackYears, co2SavedKg);
    }
}
