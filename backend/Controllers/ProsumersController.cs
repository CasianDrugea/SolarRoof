using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using SolarRoof.Api.Data;
using SolarRoof.Api.DTOs;
using SolarRoof.Api.Entities;

namespace SolarRoof.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProsumersController : ControllerBase
{
    private readonly AppDbContext _db;
    private static readonly GeometryFactory GeoFactory = new(new PrecisionModel(), 4326);

    public ProsumersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetGeoJson([FromQuery] bool includePending = false)
    {
        var query = _db.ProsumerInstallations.AsQueryable();
        if (!includePending || !User.IsInRole("Admin"))
            query = query.Where(p => p.Status == "Approved");

        var items = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();

        var features = items.Select(p => new
        {
            type = "Feature",
            id = p.Id,
            geometry = new
            {
                type = "Point",
                coordinates = new[] { p.Location.X, p.Location.Y }
            },
            properties = new
            {
                p.Id,
                p.CapacityKwp,
                p.InstallationYear,
                p.Status,
                p.CreatedAt
            }
        });

        return Ok(new { type = "FeatureCollection", features });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> ReportProsumer(CreateProsumerRequest req)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");

        var point = GeoFactory.CreatePoint(new Coordinate(req.Longitude, req.Latitude));
        point.SRID = 4326;

        var installation = new ProsumerInstallation
        {
            SubmittedByUserId = userId,
            ReviewedByAdminId = isAdmin ? userId : null,
            Location = point,
            CapacityKwp = req.CapacityKwp,
            InstallationYear = req.InstallationYear,
            Status = isAdmin ? "Approved" : "Pending"
        };

        _db.ProsumerInstallations.Add(installation);
        await _db.SaveChangesAsync();

        return Ok(new { installation.Id, installation.Status, installation.CapacityKwp });
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateProsumerStatusRequest req)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var item = await _db.ProsumerInstallations.FindAsync(id);
        if (item == null) return NotFound();

        item.Status = req.Status;
        item.ReviewedByAdminId = adminId;
        await _db.SaveChangesAsync();

        return Ok(new { item.Id, item.Status });
    }
}
