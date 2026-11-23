using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarsCrash.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateSequence(
                name: "MarsReportSeq",
                schema: "dbo");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CellNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Initials = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    IsActivated = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LookupCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LookupCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Provinces",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Provinces", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SystemSettings",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OtpVerifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<byte>(type: "tinyint", nullable: false),
                    Purpose = table.Column<byte>(type: "tinyint", nullable: false),
                    OtpHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OtpVerifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OtpVerifications_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserOfficeAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScopeLevel = table.Column<byte>(type: "tinyint", nullable: false),
                    ProvinceId = table.Column<int>(type: "int", nullable: true),
                    DistrictId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AuthorityOfficeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserOfficeAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserOfficeAssignments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Districts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProvinceId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Districts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Districts_Provinces_ProvinceId",
                        column: x => x.ProvinceId,
                        principalTable: "Provinces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuthorityOffices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OfficeType = table.Column<byte>(type: "tinyint", nullable: false),
                    StationCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: true),
                    Longitude = table.Column<double>(type: "float", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthorityOffices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuthorityOffices_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CrashReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MarsId = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaperBookBarcode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    ReporterIdNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ProvinceId = table.Column<int>(type: "int", nullable: false),
                    DistrictId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredAtStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReportedAtOfficeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    RequiresOfficerVerification = table.Column<bool>(type: "bit", nullable: false),
                    RequiresChocorEscalation = table.Column<bool>(type: "bit", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancelledReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashReports_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrashReports_AuthorityOffices_OccurredAtStationId",
                        column: x => x.OccurredAtStationId,
                        principalTable: "AuthorityOffices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrashReports_AuthorityOffices_ReportedAtOfficeId",
                        column: x => x.ReportedAtOfficeId,
                        principalTable: "AuthorityOffices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CrashReports_Provinces_ProvinceId",
                        column: x => x.ProvinceId,
                        principalTable: "Provinces",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrashContributoryFactors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    FactorCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsMajorFactor = table.Column<bool>(type: "bit", nullable: false),
                    OtherSpecify = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashContributoryFactors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashContributoryFactors_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashEnvironments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrafficControlTypeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadSignsConditionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadMarkingVisibilityCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CrashTypeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsHitAndRun = table.Column<bool>(type: "bit", nullable: false),
                    RoadFunctionalClassCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    JunctionTypeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadLayoutCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadSurfaceTypeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadSurfaceQualityCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadSurfaceConditionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LightConditionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ObstructionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OvertakingControlCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BriefDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AccidentSketchBlobKey = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashEnvironments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashEnvironments_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashLocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SapsArea = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CasNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CrNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IncidentReportNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CapturingNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CrashDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CrashTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    NumberOfVehiclesInvolved = table.Column<int>(type: "int", nullable: false),
                    IsBuiltUpArea = table.Column<bool>(type: "bit", nullable: false),
                    SpeedLimitKmh = table.Column<int>(type: "int", nullable: true),
                    RoadNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KmMarkerNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StreetOrRoadName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IntersectionWith = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Suburb = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CityOrTown = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RuralFromDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GpsX = table.Column<decimal>(type: "decimal(11,7)", precision: 11, scale: 7, nullable: true),
                    GpsY = table.Column<decimal>(type: "decimal(11,7)", precision: 11, scale: 7, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashLocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashLocations_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashOfficialReviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OccurredObNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredAccidentRegisterNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredSapsCasNo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredDepartmentName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OfficialDateStampUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    InspectedByInitials = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InspectedByRank = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InspectedBySurname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InspectedByServiceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InspectedComments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InspectedSignatureBlobKey = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReportedDepartmentName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReportedObNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedByRole = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedByInitials = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedByRank = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedBySurname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedByServiceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedBySignatureBlobKey = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashOfficialReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashOfficialReviews_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashVehicles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VehicleLetter = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VehicleTypeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VehicleTypeOther = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegistrationCountryCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RegistrationCountryOther = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LicenceAndDiscNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ColourAndMake = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Model = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VinNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TrailerLicenceNumbers = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SpecialFunctionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CarriedPassengersForRewardCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DriverLicenceFitsVehicleCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PrivateOrBusinessUseCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BreakdownCompanyDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PositionBeforeCrashCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ManoeuvreCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoadSegmentGradeCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TyreBurstObservedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VehicleLightsConditionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SpecialObservationComment = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashVehicles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashVehicles_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashWitnesses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SurnameAndInitials = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IdType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IdNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WorkOrContactAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CellOrOtherPhone = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashWitnesses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashWitnesses_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SectionProgress",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionCode = table.Column<byte>(type: "tinyint", nullable: false),
                    IsSaved = table.Column<bool>(type: "bit", nullable: false),
                    LastSavedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SectionProgress", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SectionProgress_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StationTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromOfficeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToStationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StationTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StationTransfers_AuthorityOffices_FromOfficeId",
                        column: x => x.FromOfficeId,
                        principalTable: "AuthorityOffices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StationTransfers_AuthorityOffices_ToStationId",
                        column: x => x.ToStationId,
                        principalTable: "AuthorityOffices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StationTransfers_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashWeatherConditions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashEnvironmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WeatherCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OtherSpecify = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashWeatherConditions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashWeatherConditions_CrashEnvironments_CrashEnvironmentId",
                        column: x => x.CrashEnvironmentId,
                        principalTable: "CrashEnvironments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashDangerousGoods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DangerousGoodsCarriedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SpillageObservedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VapourObservedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PlacardDisplayedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UnNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CompanyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EmergencyServicesActivated = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashDangerousGoods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashDangerousGoods_CrashVehicles_CrashVehicleId",
                        column: x => x.CrashVehicleId,
                        principalTable: "CrashVehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrashPersons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Role = table.Column<byte>(type: "tinyint", nullable: false),
                    PartyCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SeatingPositionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IdType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IdNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Age = table.Column<int>(type: "int", nullable: true),
                    CountryOfOrigin = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Nationality = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Surname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Initials = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FullNames = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResidentialAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CellPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OtherPhone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    WorkAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PopulationGroupCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GenderCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    InjurySeverityCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AmbulanceAndHospital = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SeatbeltHelmetCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChildRestraintCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AlcoholSuspectedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AlcoholTestCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DrugSuspectedCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DrugTestCode = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashPersons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashPersons_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CrashPersons_CrashVehicles_CrashVehicleId",
                        column: x => x.CrashVehicleId,
                        principalTable: "CrashVehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CrashVehicleDamages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DamageZoneCode = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrashVehicleDamages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrashVehicleDamages_CrashVehicles_CrashVehicleId",
                        column: x => x.CrashVehicleId,
                        principalTable: "CrashVehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashVehicleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CrashPersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageBlobKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Sha256Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ReviewStatus = table.Column<byte>(type: "tinyint", nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Attachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Attachments_CrashPersons_CrashPersonId",
                        column: x => x.CrashPersonId,
                        principalTable: "CrashPersons",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Attachments_CrashReports_CrashReportId",
                        column: x => x.CrashReportId,
                        principalTable: "CrashReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Attachments_CrashVehicles_CrashVehicleId",
                        column: x => x.CrashVehicleId,
                        principalTable: "CrashVehicles",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DriverLicences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashPersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LicenceType = table.Column<byte>(type: "tinyint", nullable: false),
                    LicenceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    LicenceCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PrPdCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PrPdExpiryDate = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DriverLicences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DriverLicences_CrashPersons_CrashPersonId",
                        column: x => x.CrashPersonId,
                        principalTable: "CrashPersons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PedestrianDetails",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CrashPersonId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PositionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LocationCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ManoeuvreCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ActionCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClothingColourCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PedestrianManoeuvreCode = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedestrianDetails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PedestrianDetails_CrashPersons_CrashPersonId",
                        column: x => x.CrashPersonId,
                        principalTable: "CrashPersons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_CellNumber",
                table: "AspNetUsers",
                column: "CellNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_IdNumber",
                table: "AspNetUsers",
                column: "IdNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_CrashPersonId",
                table: "Attachments",
                column: "CrashPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_CrashReportId",
                table: "Attachments",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_CrashVehicleId",
                table: "Attachments",
                column: "CrashVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_CrashReportId_OccurredAtUtc",
                table: "AuditLogs",
                columns: new[] { "CrashReportId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AuthorityOffices_DistrictId",
                table: "AuthorityOffices",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_AuthorityOffices_StationCode",
                table: "AuthorityOffices",
                column: "StationCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashContributoryFactors_CrashReportId",
                table: "CrashContributoryFactors",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashDangerousGoods_CrashVehicleId",
                table: "CrashDangerousGoods",
                column: "CrashVehicleId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashEnvironments_CrashReportId",
                table: "CrashEnvironments",
                column: "CrashReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashLocations_CrashReportId",
                table: "CrashLocations",
                column: "CrashReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashOfficialReviews_CrashReportId",
                table: "CrashOfficialReviews",
                column: "CrashReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashPersons_CrashReportId",
                table: "CrashPersons",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashPersons_CrashVehicleId",
                table: "CrashPersons",
                column: "CrashVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_CreatedByUserId",
                table: "CrashReports",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_MarsId",
                table: "CrashReports",
                column: "MarsId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_OccurredAtStationId",
                table: "CrashReports",
                column: "OccurredAtStationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_ProvinceId_DistrictId_OccurredAtStationId_Status",
                table: "CrashReports",
                columns: new[] { "ProvinceId", "DistrictId", "OccurredAtStationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_ReportedAtOfficeId",
                table: "CrashReports",
                column: "ReportedAtOfficeId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashReports_Status_ExpiresAtUtc",
                table: "CrashReports",
                columns: new[] { "Status", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrashVehicleDamages_CrashVehicleId",
                table: "CrashVehicleDamages",
                column: "CrashVehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashVehicles_CrashReportId",
                table: "CrashVehicles",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashWeatherConditions_CrashEnvironmentId",
                table: "CrashWeatherConditions",
                column: "CrashEnvironmentId");

            migrationBuilder.CreateIndex(
                name: "IX_CrashWitnesses_CrashReportId",
                table: "CrashWitnesses",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_Districts_ProvinceId",
                table: "Districts",
                column: "ProvinceId");

            migrationBuilder.CreateIndex(
                name: "IX_DriverLicences_CrashPersonId",
                table: "DriverLicences",
                column: "CrashPersonId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LookupCodes_Category_Code",
                table: "LookupCodes",
                columns: new[] { "Category", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OtpVerifications_UserId",
                table: "OtpVerifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PedestrianDetails_CrashPersonId",
                table: "PedestrianDetails",
                column: "CrashPersonId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Provinces_Code",
                table: "Provinces",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SectionProgress_CrashReportId",
                table: "SectionProgress",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_StationTransfers_CrashReportId",
                table: "StationTransfers",
                column: "CrashReportId");

            migrationBuilder.CreateIndex(
                name: "IX_StationTransfers_FromOfficeId",
                table: "StationTransfers",
                column: "FromOfficeId");

            migrationBuilder.CreateIndex(
                name: "IX_StationTransfers_ToStationId",
                table: "StationTransfers",
                column: "ToStationId");

            migrationBuilder.CreateIndex(
                name: "IX_UserOfficeAssignments_UserId",
                table: "UserOfficeAssignments",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Attachments");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "CrashContributoryFactors");

            migrationBuilder.DropTable(
                name: "CrashDangerousGoods");

            migrationBuilder.DropTable(
                name: "CrashLocations");

            migrationBuilder.DropTable(
                name: "CrashOfficialReviews");

            migrationBuilder.DropTable(
                name: "CrashVehicleDamages");

            migrationBuilder.DropTable(
                name: "CrashWeatherConditions");

            migrationBuilder.DropTable(
                name: "CrashWitnesses");

            migrationBuilder.DropTable(
                name: "DriverLicences");

            migrationBuilder.DropTable(
                name: "LookupCodes");

            migrationBuilder.DropTable(
                name: "OtpVerifications");

            migrationBuilder.DropTable(
                name: "PedestrianDetails");

            migrationBuilder.DropTable(
                name: "RefreshTokens");

            migrationBuilder.DropTable(
                name: "SectionProgress");

            migrationBuilder.DropTable(
                name: "StationTransfers");

            migrationBuilder.DropTable(
                name: "SystemSettings");

            migrationBuilder.DropTable(
                name: "UserOfficeAssignments");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "CrashEnvironments");

            migrationBuilder.DropTable(
                name: "CrashPersons");

            migrationBuilder.DropTable(
                name: "CrashVehicles");

            migrationBuilder.DropTable(
                name: "CrashReports");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "AuthorityOffices");

            migrationBuilder.DropTable(
                name: "Districts");

            migrationBuilder.DropTable(
                name: "Provinces");

            migrationBuilder.DropSequence(
                name: "MarsReportSeq",
                schema: "dbo");
        }
    }
}
