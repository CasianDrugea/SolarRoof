using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SolarRoof.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Email = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: false),
                    FullName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProsumerInstallations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SubmittedByUserId = table.Column<int>(type: "integer", nullable: false),
                    ReviewedByAdminId = table.Column<int>(type: "integer", nullable: true),
                    Location = table.Column<Point>(type: "geometry(Point, 4326)", nullable: false),
                    CapacityKwp = table.Column<double>(type: "double precision", nullable: false),
                    InstallationYear = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProsumerInstallations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProsumerInstallations_Users_ReviewedByAdminId",
                        column: x => x.ReviewedByAdminId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProsumerInstallations_Users_SubmittedByUserId",
                        column: x => x.SubmittedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RoofSimulations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    SectorId = table.Column<int>(type: "integer", nullable: false),
                    BuildingLabel = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    RoofPolygon = table.Column<Polygon>(type: "geometry(Polygon, 4326)", nullable: false),
                    UsableAreaSqm = table.Column<double>(type: "double precision", nullable: false),
                    Orientation = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    TiltDegrees = table.Column<int>(type: "integer", nullable: false),
                    InstalledPowerKwp = table.Column<double>(type: "double precision", nullable: false),
                    AnnualProductionKwh = table.Column<double>(type: "double precision", nullable: false),
                    EstimatedCostRon = table.Column<double>(type: "double precision", nullable: false),
                    PaybackYears = table.Column<double>(type: "double precision", nullable: false),
                    Co2SavedKg = table.Column<double>(type: "double precision", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoofSimulations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoofSimulations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SystemParameters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UpdatedByAdminId = table.Column<int>(type: "integer", nullable: false),
                    SolarIrradianceKwhM2 = table.Column<double>(type: "double precision", nullable: false),
                    ElectricityPriceRon = table.Column<double>(type: "double precision", nullable: false),
                    CostPerKwpRon = table.Column<double>(type: "double precision", nullable: false),
                    PerformanceRatio = table.Column<double>(type: "double precision", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemParameters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SystemParameters_Users_UpdatedByAdminId",
                        column: x => x.UpdatedByAdminId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProsumerInstallations_Location",
                table: "ProsumerInstallations",
                column: "Location")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_ProsumerInstallations_ReviewedByAdminId",
                table: "ProsumerInstallations",
                column: "ReviewedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_ProsumerInstallations_SubmittedByUserId",
                table: "ProsumerInstallations",
                column: "SubmittedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_RoofSimulations_RoofPolygon",
                table: "RoofSimulations",
                column: "RoofPolygon")
                .Annotation("Npgsql:IndexMethod", "GIST");

            migrationBuilder.CreateIndex(
                name: "IX_RoofSimulations_UserId",
                table: "RoofSimulations",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemParameters_UpdatedByAdminId",
                table: "SystemParameters",
                column: "UpdatedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProsumerInstallations");

            migrationBuilder.DropTable(
                name: "RoofSimulations");

            migrationBuilder.DropTable(
                name: "SystemParameters");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
