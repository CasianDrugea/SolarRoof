using Microsoft.EntityFrameworkCore;
using SolarRoof.Api.Entities;

namespace SolarRoof.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        if (!await db.Users.AnyAsync())
        {
            var admin = new User
            {
                Email = "admin@solarroof.ro",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                FullName = "Auditor Energetic S6",
                Role = "Admin"
            };

            var demoUser = new User
            {
                Email = "user@solarroof.ro",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123!"),
                FullName = "Proprietar Sector 6",
                Role = "User"
            };

            db.Users.AddRange(admin, demoUser);
            await db.SaveChangesAsync();

            db.SystemParameters.Add(new SystemParameter
            {
                UpdatedByAdminId = admin.Id,
                SolarIrradianceKwhM2 = 1350.0,
                ElectricityPriceRon = 1.30,
                CostPerKwpRon = 4500.0,
                PerformanceRatio = 0.82
            });

            await db.SaveChangesAsync();
        }
    }
}
