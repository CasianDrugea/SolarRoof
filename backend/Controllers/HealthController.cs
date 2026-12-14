using Microsoft.AspNetCore.Mvc;
using SolarRoof.Api.Data;

namespace SolarRoof.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetStatus()
    {
        var canConnect = await _db.Database.CanConnectAsync();
        return Ok(new
        {
            status = canConnect ? "Healthy" : "Unhealthy",
            databaseConnected = canConnect,
            timestamp = DateTime.UtcNow
        });
    }
}
