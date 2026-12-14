using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SolarRoof.Api.Data;
using SolarRoof.Api.DTOs;
using SolarRoof.Api.Entities;

namespace SolarRoof.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParametersController : ControllerBase
{
    private readonly AppDbContext _db;

    public ParametersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetCurrent()
    {
        var param = await _db.SystemParameters.OrderByDescending(p => p.Id).FirstOrDefaultAsync();
        return Ok(param ?? new SystemParameter());
    }

    [Authorize(Roles = "Admin")]
    [HttpPut]
    public async Task<IActionResult> Update(UpdateParametersRequest req)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var param = await _db.SystemParameters.OrderByDescending(p => p.Id).FirstOrDefaultAsync();

        if (param == null)
        {
            param = new SystemParameter();
            _db.SystemParameters.Add(param);
        }

        param.UpdatedByAdminId = adminId;
        param.SolarIrradianceKwhM2 = req.SolarIrradianceKwhM2;
        param.ElectricityPriceRon = req.ElectricityPriceRon;
        param.CostPerKwpRon = req.CostPerKwpRon;
        param.PerformanceRatio = req.PerformanceRatio;
        param.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(param);
    }
}
