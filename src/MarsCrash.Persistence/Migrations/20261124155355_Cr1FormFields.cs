using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarsCrash.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Cr1FormFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActionOther",
                table: "PedestrianDetails",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClothingOther",
                table: "PedestrianDetails",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LicenceCodeOther",
                table: "DriverLicences",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherPhone",
                table: "CrashWitnesses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherPhoneType",
                table: "CrashWitnesses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PostalCode",
                table: "CrashWitnesses",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ManoeuvreOther",
                table: "CrashVehicles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SpecialFunctionOther",
                table: "CrashVehicles",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AnyPassengersOrPedestrians",
                table: "CrashPersons",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherPhoneType",
                table: "CrashPersons",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BetweenTowns",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompassDirection",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FormOfCurrent",
                table: "CrashLocations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FormOfTotal",
                table: "CrashLocations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NoOfAppendices",
                table: "CrashLocations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RuralApproxKm",
                table: "CrashLocations",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuralAtIntersection",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuralFromPoint",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuralMarkerKm",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuralMarkerRoadSection",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RuralNextCityTown",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TownAtIntersection",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TownOrBetween",
                table: "CrashLocations",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CrashTypeSpecify",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObstructionOther",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RoadFunctionalOther",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RoadSignsOther",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrafficControlSpecify",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WeatherOther",
                table: "CrashEnvironments",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActionOther",
                table: "PedestrianDetails");

            migrationBuilder.DropColumn(
                name: "ClothingOther",
                table: "PedestrianDetails");

            migrationBuilder.DropColumn(
                name: "LicenceCodeOther",
                table: "DriverLicences");

            migrationBuilder.DropColumn(
                name: "OtherPhone",
                table: "CrashWitnesses");

            migrationBuilder.DropColumn(
                name: "OtherPhoneType",
                table: "CrashWitnesses");

            migrationBuilder.DropColumn(
                name: "PostalCode",
                table: "CrashWitnesses");

            migrationBuilder.DropColumn(
                name: "ManoeuvreOther",
                table: "CrashVehicles");

            migrationBuilder.DropColumn(
                name: "SpecialFunctionOther",
                table: "CrashVehicles");

            migrationBuilder.DropColumn(
                name: "AnyPassengersOrPedestrians",
                table: "CrashPersons");

            migrationBuilder.DropColumn(
                name: "OtherPhoneType",
                table: "CrashPersons");

            migrationBuilder.DropColumn(
                name: "BetweenTowns",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "CompassDirection",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "FormOfCurrent",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "FormOfTotal",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "NoOfAppendices",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralApproxKm",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralAtIntersection",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralFromPoint",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralMarkerKm",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralMarkerRoadSection",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "RuralNextCityTown",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "TownAtIntersection",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "TownOrBetween",
                table: "CrashLocations");

            migrationBuilder.DropColumn(
                name: "CrashTypeSpecify",
                table: "CrashEnvironments");

            migrationBuilder.DropColumn(
                name: "ObstructionOther",
                table: "CrashEnvironments");

            migrationBuilder.DropColumn(
                name: "RoadFunctionalOther",
                table: "CrashEnvironments");

            migrationBuilder.DropColumn(
                name: "RoadSignsOther",
                table: "CrashEnvironments");

            migrationBuilder.DropColumn(
                name: "TrafficControlSpecify",
                table: "CrashEnvironments");

            migrationBuilder.DropColumn(
                name: "WeatherOther",
                table: "CrashEnvironments");
        }
    }
}
