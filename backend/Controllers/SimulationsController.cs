using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarRoof.Api.Data;
using SolarRoof.Api.DTOs;
using SolarRoof.Api.Entities;
using SolarRoof.Api.Services;

namespace SolarRoof.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SimulationsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly SolarCalculationService _solarService;

    public SimulationsController(AppDbContext db, SolarCalculationService solarService)
    {
        _db = db;
        _solarService = solarService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllGeoJson()
    {
        var sims = await _db.RoofSimulations
            .Include(s => s.User)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();

        var features = sims.Select(s => new
        {
            type = "Feature",
            id = s.Id,
            geometry = new
            {
                type = "Polygon",
                coordinates = new[] { s.RoofPolygon.ExteriorRing.Coordinates.Select(c => new[] { c.X, c.Y }).ToArray() }
            },
            properties = new
            {
                s.Id,
                s.UserId,
                userName = s.User.FullName,
                s.SectorId,
                s.BuildingLabel,
                s.UsableAreaSqm,
                s.Orientation,
                s.TiltDegrees,
                s.InstalledPowerKwp,
                s.AnnualProductionKwh,
                s.EstimatedCostRon,
                s.PaybackYears,
                s.Co2SavedKg,
                s.CreatedAt
            }
        });

        return Ok(new { type = "FeatureCollection", features });
    }

    [Authorize]
    [HttpPost]
    public async Task<ActionResult<SimulationResultDto>> Create(CreateSimulationRequest req)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var user = await _db.Users.FindAsync(userId);
        if (user == null) return Unauthorized();

        var polygon = _solarService.BuildPolygonFromGeoJson(req.Coordinates);
        var (areaSqm, nearbyCount) = await _solarService.ComputeSpatialMetricsAsync(polygon);

        if (areaSqm < 4.0)
            return BadRequest(new { message = "Suprafața desenată este prea mică (minim 4 m²)." });

        var (powerKwp, annualKwh, costRon, paybackYears, co2Kg) =
            await _solarService.CalculateSolarPotentialAsync(areaSqm, req.Orientation, req.TiltDegrees);

        var sim = new RoofSimulation
        {
            UserId = userId,
            SectorId = req.SectorId == 0 ? 6 : req.SectorId,
            BuildingLabel = string.IsNullOrWhiteSpace(req.BuildingLabel) ? "Acoperiș Sector 6" : req.BuildingLabel.Trim(),
            RoofPolygon = polygon,
            UsableAreaSqm = areaSqm,
            Orientation = req.Orientation.ToUpperInvariant(),
            TiltDegrees = req.TiltDegrees,
            InstalledPowerKwp = powerKwp,
            AnnualProductionKwh = annualKwh,
            EstimatedCostRon = costRon,
            PaybackYears = paybackYears,
            Co2SavedKg = co2Kg
        };

        _db.RoofSimulations.Add(sim);
        await _db.SaveChangesAsync();

        var ringCoords = new[] { sim.RoofPolygon.ExteriorRing.Coordinates.Select(c => new[] { c.X, c.Y }).ToArray() };

        return Ok(new SimulationResultDto(
            sim.Id, sim.UserId, user.FullName, sim.SectorId, sim.BuildingLabel,
            sim.UsableAreaSqm, sim.Orientation, sim.TiltDegrees, sim.InstalledPowerKwp,
            sim.AnnualProductionKwh, sim.EstimatedCostRon, sim.PaybackYears, sim.Co2SavedKg,
            nearbyCount, sim.CreatedAt, ringCoords
        ));
    }

    [Authorize]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");

        var sim = await _db.RoofSimulations.FindAsync(id);
        if (sim == null) return NotFound();
        if (sim.UserId != userId && !isAdmin) return Forbid();

        _db.RoofSimulations.Remove(sim);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
