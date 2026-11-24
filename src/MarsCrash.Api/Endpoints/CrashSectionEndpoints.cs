using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Specifications;
using MarsCrash.Domain.Auditing;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Api.Endpoints;

#region Section Request DTOs
public sealed record SaveSectionALocationRequest(
    string? SapsArea, string? CasNumber, string? CrNumber, string? IncidentReportNumber,
    DateOnly CrashDate, TimeOnly CrashTime, int NumberOfVehiclesInvolved,
    bool IsBuiltUpArea, int? SpeedLimitKmh, string? RoadNumber, string? KmMarkerNumber,
    string? StreetOrRoadName, string? IntersectionWith, string? Suburb, string? CityOrTown,
    string? RuralFromDescription, decimal? GpsX, decimal? GpsY);

public sealed record VehicleItemDto(
    string VehicleLetter, string? VehicleTypeCode, string? VehicleTypeOther,
    string? RegistrationCountryCode, string? LicenceAndDiscNumber, string? ColourAndMake,
    string? Model, string? VinNumber, string? TrailerLicenceNumbers, string? SpecialFunctionCode,
    string? CarriedPassengersForRewardCode, string? DriverLicenceFitsVehicleCode,
    string? PrivateOrBusinessUseCode, string? BreakdownCompanyDetails,
    string? PositionBeforeCrashCode, string? ManoeuvreCode, string? RoadSegmentGradeCode,
    string? TyreBurstObservedCode, string? VehicleLightsConditionCode, string? SpecialObservationComment,
    List<string> DamageZoneCodes,
    DangerousGoodsDto? DangerousGoods);

public sealed record DangerousGoodsDto(
    string? DangerousGoodsCarriedCode, string? SpillageObservedCode, string? VapourObservedCode,
    string? PlacardDisplayedCode, string? UnNumber, string? CompanyName, string? EmergencyServicesActivated);

public sealed record SaveSectionBVehiclesRequest(List<VehicleItemDto> Vehicles);

public sealed record PersonItemDto(
    PersonRole Role, string PartyCode, string? VehicleLetter, string? SeatingPositionCode,
    string? IdType, string? IdNumber, int? Age, string? CountryOfOrigin, string? Nationality,
    string? Surname, string? Initials, string? FullNames, string? ResidentialAddress,
    string? CellPhone, string? OtherPhone, string? WorkAddress, string? PopulationGroupCode,
    string? GenderCode, string? InjurySeverityCode, string? AmbulanceAndHospital,
    string? SeatbeltHelmetCode, string? ChildRestraintCode,
    string? AlcoholSuspectedCode, string? AlcoholTestCode, string? DrugSuspectedCode, string? DrugTestCode,
    DriverLicenceDto? DriverLicence, PedestrianDto? PedestrianDetails);

public sealed record DriverLicenceDto(
    DriverLicenceType LicenceType, string? LicenceNumber, DateOnly? IssueDate,
    string? LicenceCode, string? PrPdCode, DateOnly? PrPdExpiryDate);

public sealed record PedestrianDto(
    string? PositionCode, string? LocationCode, string? ManoeuvreCode,
    string? ActionCode, string? ClothingColourCode, string? PedestrianManoeuvreCode);

public sealed record SaveSectionCPersonsRequest(List<PersonItemDto> Persons);

public sealed record SaveSectionDEnvironmentRequest(
    string? TrafficControlTypeCode, string? RoadSignsConditionCode, string? RoadMarkingVisibilityCode,
    string? CrashTypeCode, bool IsHitAndRun, string? RoadFunctionalClassCode, string? JunctionTypeCode,
    string? RoadLayoutCode, string? RoadSurfaceTypeCode, string? RoadSurfaceQualityCode,
    string? RoadSurfaceConditionCode, string? LightConditionCode, string? ObstructionCode,
    string? OvertakingControlCode, string? BriefDescription, List<string> WeatherCodes);

public sealed record FactorItemDto(ContributoryFactorCategory Category, string FactorCode, bool IsMajorFactor, string? OtherSpecify);
public sealed record WitnessItemDto(string SurnameAndInitials, string? IdType, string? IdNumber, string? WorkOrContactAddress, string? CellOrOtherPhone);
public sealed record SaveSectionFFactorsWitnessesRequest(List<FactorItemDto> Factors, List<WitnessItemDto> Witnesses);

public sealed record SaveSectionGOfficialRequest(
    string? OccurredObNumber, string? OccurredAccidentRegisterNo, string? OccurredSapsCasNo,
    string? OccurredDepartmentName, string? CapturingNumber,
    string? InspectedByInitials, string? InspectedByRank, string? InspectedBySurname,
    string? InspectedByServiceNumber, string? InspectedComments,
    string? ReportedDepartmentName, string? ReportedObNumber, string? CompletedByRole,
    string? CompletedByInitials, string? CompletedByRank, string? CompletedBySurname,
    string? CompletedByServiceNumber);
#endregion

public static class CrashSectionEndpoints
{
    public static void MapCrashSectionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/crash-reports/{id:guid}")
            .WithTags("CR1 Modular Sections A-G & Submit")
            .RequireAuthorization();

        // SECTION A: Header & Location
        group.MapPut("/section-a", async (
            Guid id, SaveSectionALocationRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashLocation, Guid> locRepo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            var loc = report!.Location;
            if (loc is null)
            {
                loc = new CrashLocation { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await locRepo.AddAsync(loc, ct);
            }

            loc.SapsArea = req.SapsArea?.ToUpperInvariant();
            loc.CasNumber = req.CasNumber?.ToUpperInvariant();
            loc.CrNumber = req.CrNumber?.ToUpperInvariant();
            loc.IncidentReportNumber = req.IncidentReportNumber?.ToUpperInvariant();
            loc.CrashDate = req.CrashDate;
            loc.CrashTime = req.CrashTime;
            loc.NumberOfVehiclesInvolved = req.NumberOfVehiclesInvolved;
            loc.IsBuiltUpArea = req.IsBuiltUpArea;
            loc.SpeedLimitKmh = req.SpeedLimitKmh;
            loc.RoadNumber = req.RoadNumber?.ToUpperInvariant();
            loc.KmMarkerNumber = req.KmMarkerNumber?.ToUpperInvariant();
            loc.StreetOrRoadName = req.StreetOrRoadName?.ToUpperInvariant();
            loc.IntersectionWith = req.IntersectionWith?.ToUpperInvariant();
            loc.Suburb = req.Suburb?.ToUpperInvariant();
            loc.CityOrTown = req.CityOrTown?.ToUpperInvariant();
            loc.RuralFromDescription = req.RuralFromDescription?.ToUpperInvariant();
            loc.GpsX = req.GpsX;
            loc.GpsY = req.GpsY;

            report.MarkSectionSaved(SectionCode.A, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.A, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "A", status = report.Status.ToString(), report.UpdatedAtUtc });
        });

        // SECTION B: Vehicles (A, B, C...) + Damage Zones + Dangerous Goods
        group.MapPut("/section-b", async (
            Guid id, SaveSectionBVehiclesRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashVehicle, Guid> vehicleRepo, IRepository<CrashVehicleDamage, Guid> damageRepo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            foreach (var vDto in req.Vehicles)
            {
                var letter = vDto.VehicleLetter.Trim().ToUpperInvariant();
                var existing = report!.Vehicles.FirstOrDefault(v => v.VehicleLetter == letter);
                if (existing is null)
                {
                    existing = new CrashVehicle { Id = Guid.NewGuid(), CrashReportId = report.Id, VehicleLetter = letter };
                    await vehicleRepo.AddAsync(existing, ct);
                }

                existing.VehicleTypeCode = vDto.VehicleTypeCode;
                existing.VehicleTypeOther = vDto.VehicleTypeOther?.ToUpperInvariant();
                existing.RegistrationCountryCode = vDto.RegistrationCountryCode;
                existing.LicenceAndDiscNumber = vDto.LicenceAndDiscNumber?.ToUpperInvariant();
                existing.ColourAndMake = vDto.ColourAndMake?.ToUpperInvariant();
                existing.Model = vDto.Model?.ToUpperInvariant();
                existing.VinNumber = vDto.VinNumber?.ToUpperInvariant();
                existing.TrailerLicenceNumbers = vDto.TrailerLicenceNumbers?.ToUpperInvariant();
                existing.SpecialFunctionCode = vDto.SpecialFunctionCode;
                existing.CarriedPassengersForRewardCode = vDto.CarriedPassengersForRewardCode;
                existing.DriverLicenceFitsVehicleCode = vDto.DriverLicenceFitsVehicleCode;
                existing.PrivateOrBusinessUseCode = vDto.PrivateOrBusinessUseCode;
                existing.BreakdownCompanyDetails = vDto.BreakdownCompanyDetails?.ToUpperInvariant();
                existing.PositionBeforeCrashCode = vDto.PositionBeforeCrashCode;
                existing.ManoeuvreCode = vDto.ManoeuvreCode;
                existing.RoadSegmentGradeCode = vDto.RoadSegmentGradeCode;
                existing.TyreBurstObservedCode = vDto.TyreBurstObservedCode;
                existing.VehicleLightsConditionCode = vDto.VehicleLightsConditionCode;
                existing.SpecialObservationComment = vDto.SpecialObservationComment?.ToUpperInvariant();

                foreach (var oldDmg in existing.DamageZones.ToList())
                    damageRepo.Remove(oldDmg);

                foreach (var code in vDto.DamageZoneCodes.Distinct())
                    await damageRepo.AddAsync(new CrashVehicleDamage { Id = Guid.NewGuid(), CrashVehicleId = existing.Id, DamageZoneCode = code }, ct);

                if (vDto.DangerousGoods is not null)
                {
                    existing.DangerousGoods ??= new CrashDangerousGoods { Id = Guid.NewGuid(), CrashVehicleId = existing.Id };
                    existing.DangerousGoods.DangerousGoodsCarriedCode = vDto.DangerousGoods.DangerousGoodsCarriedCode;
                    existing.DangerousGoods.SpillageObservedCode = vDto.DangerousGoods.SpillageObservedCode;
                    existing.DangerousGoods.VapourObservedCode = vDto.DangerousGoods.VapourObservedCode;
                    existing.DangerousGoods.PlacardDisplayedCode = vDto.DangerousGoods.PlacardDisplayedCode;
                    existing.DangerousGoods.UnNumber = vDto.DangerousGoods.UnNumber?.ToUpperInvariant();
                    existing.DangerousGoods.CompanyName = vDto.DangerousGoods.CompanyName?.ToUpperInvariant();
                    existing.DangerousGoods.EmergencyServicesActivated = vDto.DangerousGoods.EmergencyServicesActivated?.ToUpperInvariant();
                }
            }

            report!.MarkSectionSaved(SectionCode.B, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.B, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "B", status = report.Status.ToString(), vehicleCount = req.Vehicles.Count });
        });

        // SECTION C & E: Unified Drivers, Passengers & Pedestrians (P, Q)
        group.MapPut("/section-c", async (
            Guid id, SaveSectionCPersonsRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashPerson, Guid> personRepo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            // Replace Drivers/Passengers (keep Pedestrians if calling section-c, or pass all persons cleanly)
            foreach (var old in report!.Persons.Where(p => p.Role is PersonRole.Driver or PersonRole.Passenger).ToList())
                personRepo.Remove(old);

            var vehicleByLetter = report.Vehicles.ToDictionary(v => v.VehicleLetter, v => v.Id, StringComparer.OrdinalIgnoreCase);

            foreach (var pDto in req.Persons.Where(p => p.Role is PersonRole.Driver or PersonRole.Passenger))
            {
                Guid? vehicleId = !string.IsNullOrWhiteSpace(pDto.VehicleLetter) && vehicleByLetter.TryGetValue(pDto.VehicleLetter.Trim(), out var vid)
                    ? vid : null;

                var person = MapPerson(report.Id, vehicleId, pDto);
                await personRepo.AddAsync(person, ct);
            }

            report.MarkSectionSaved(SectionCode.C, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.C, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "C", status = report.Status.ToString() });
        });

        group.MapPut("/section-e", async (
            Guid id, SaveSectionCPersonsRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashPerson, Guid> personRepo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            foreach (var old in report!.Persons.Where(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist).ToList())
                personRepo.Remove(old);

            foreach (var pDto in req.Persons.Where(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist))
                await personRepo.AddAsync(MapPerson(report.Id, null, pDto), ct);

            report.MarkSectionSaved(SectionCode.E, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.E, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "E", status = report.Status.ToString() });
        });

        // SECTION D: Environment, Weather & Brief Description
        group.MapPut("/section-d", async (
            Guid id, SaveSectionDEnvironmentRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashEnvironment, Guid> envRepo, IRepository<CrashWeatherCondition, Guid> weatherRepo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            var env = report!.Environment;
            if (env is null)
            {
                env = new CrashEnvironment { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await envRepo.AddAsync(env, ct);
            }

            env.TrafficControlTypeCode = req.TrafficControlTypeCode;
            env.RoadSignsConditionCode = req.RoadSignsConditionCode;
            env.RoadMarkingVisibilityCode = req.RoadMarkingVisibilityCode;
            env.CrashTypeCode = req.CrashTypeCode;
            env.IsHitAndRun = req.IsHitAndRun;
            env.RoadFunctionalClassCode = req.RoadFunctionalClassCode;
            env.JunctionTypeCode = req.JunctionTypeCode;
            env.RoadLayoutCode = req.RoadLayoutCode;
            env.RoadSurfaceTypeCode = req.RoadSurfaceTypeCode;
            env.RoadSurfaceQualityCode = req.RoadSurfaceQualityCode;
            env.RoadSurfaceConditionCode = req.RoadSurfaceConditionCode;
            env.LightConditionCode = req.LightConditionCode;
            env.ObstructionCode = req.ObstructionCode;
            env.OvertakingControlCode = req.OvertakingControlCode;
            env.BriefDescription = req.BriefDescription;

            foreach (var oldW in env.WeatherConditions.ToList())
                weatherRepo.Remove(oldW);

            foreach (var code in req.WeatherCodes.Distinct())
                await weatherRepo.AddAsync(new CrashWeatherCondition { Id = Guid.NewGuid(), CrashEnvironmentId = env.Id, WeatherCode = code }, ct);

            report.MarkSectionSaved(SectionCode.D, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.D, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "D", status = report.Status.ToString() });
        });

        // SECTION F: Contributory Factors (Enforces MAX 1 Major Factor) & Witnesses
        group.MapPut("/section-f", async (
            Guid id, SaveSectionFFactorsWitnessesRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashContributoryFactor, Guid> factorRepo, IRepository<CrashWitness, Guid> witnessRepo,
            IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct) =>
        {
            if (req.Factors.Count(f => f.IsMajorFactor) > 1)
                return Results.BadRequest(new { error = "CR1 Rule: Only ONE Major Contributory Factor may be encircled." });

            var (report, err) = await LoadEditableReportAsync(id, currentUser, reportRepo, ct);
            if (err is not null) return err;

            foreach (var oldF in report!.ContributoryFactors.ToList()) factorRepo.Remove(oldF);
            foreach (var oldW in report.Witnesses.ToList()) witnessRepo.Remove(oldW);

            foreach (var f in req.Factors)
            {
                await factorRepo.AddAsync(new CrashContributoryFactor
                {
                    Id = Guid.NewGuid(),
                    CrashReportId = report.Id,
                    Category = f.Category,
                    FactorCode = f.FactorCode,
                    IsMajorFactor = f.IsMajorFactor,
                    OtherSpecify = f.OtherSpecify?.ToUpperInvariant()
                }, ct);
            }

            foreach (var w in req.Witnesses)
            {
                await witnessRepo.AddAsync(new CrashWitness
                {
                    Id = Guid.NewGuid(),
                    CrashReportId = report.Id,
                    SurnameAndInitials = w.SurnameAndInitials.ToUpperInvariant(),
                    IdType = w.IdType,
                    IdNumber = w.IdNumber,
                    WorkOrContactAddress = w.WorkOrContactAddress?.ToUpperInvariant(),
                    CellOrOtherPhone = w.CellOrOtherPhone
                }, ct);
            }

            report.MarkSectionSaved(SectionCode.F, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.F, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "F", status = report.Status.ToString() });
        });

        // SECTION G: Official Law Enforcement Use ONLY (Locked to Officers & Admins)
        group.MapPut("/section-g", async (
            Guid id, SaveSectionGOfficialRequest req,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<CrashOfficialReview, Guid> reviewRepo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();

            var rev = report.OfficialReview;
            if (rev is null)
            {
                rev = new CrashOfficialReview { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await reviewRepo.AddAsync(rev, ct);
            }

            rev.OccurredObNumber = req.OccurredObNumber?.ToUpperInvariant();
            rev.OccurredAccidentRegisterNo = req.OccurredAccidentRegisterNo?.ToUpperInvariant();
            rev.OccurredSapsCasNo = req.OccurredSapsCasNo?.ToUpperInvariant();
            rev.OccurredDepartmentName = req.OccurredDepartmentName?.ToUpperInvariant();
            rev.OfficialDateStampUtc = DateTimeOffset.UtcNow;
            rev.InspectedByInitials = req.InspectedByInitials?.ToUpperInvariant();
            rev.InspectedByRank = req.InspectedByRank?.ToUpperInvariant();
            rev.InspectedBySurname = req.InspectedBySurname?.ToUpperInvariant();
            rev.InspectedByServiceNumber = req.InspectedByServiceNumber?.ToUpperInvariant();
            rev.InspectedComments = req.InspectedComments;
            rev.ReportedDepartmentName = req.ReportedDepartmentName?.ToUpperInvariant();
            rev.ReportedObNumber = req.ReportedObNumber?.ToUpperInvariant();
            rev.CompletedByRole = req.CompletedByRole?.ToUpperInvariant();
            rev.CompletedByInitials = req.CompletedByInitials?.ToUpperInvariant();
            rev.CompletedByRank = req.CompletedByRank?.ToUpperInvariant();
            rev.CompletedBySurname = req.CompletedBySurname?.ToUpperInvariant();
            rev.CompletedByServiceNumber = req.CompletedByServiceNumber?.ToUpperInvariant();
            rev.CompletedAtUtc = DateTimeOffset.UtcNow;

            if (report.Location is not null && !string.IsNullOrWhiteSpace(req.CapturingNumber))
                report.Location.CapturingNumber = req.CapturingNumber.ToUpperInvariant();

            report.MarkSectionSaved(SectionCode.G, currentUser.UserId!.Value);
            await RecordAuditAndSaveAsync(report, SectionCode.G, currentUser.UserId.Value, auditRepo, uow, ct);
            return Results.Ok(new { section = "G", status = report.Status.ToString() });
        }).RequireAuthorization(p => p.RequireRole("Officer", "DistrictAdmin", "NationalAdmin"));

        // SUBMIT: Enforces CR1 Rules 10, 11, 28 (Cross-Station) & 30 (CHoCOR)
        group.MapPost("/submit", async (
            Guid id,
            ICurrentUserContext currentUser, IRepository<CrashReport, Guid> reportRepo,
            IRepository<StationTransfer, Guid> transferRepo, IRepository<AuditLog, Guid> auditRepo,
            IUnitOfWork uow, CancellationToken ct) =>
        {
            if (currentUser.UserId is not Guid userId) return Results.Unauthorized();

            var report = await reportRepo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
            if (report is null) return Results.NotFound();
            if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return Results.Forbid();
            if (report.Status is CrashReportStatus.Submitted or CrashReportStatus.Expired or CrashReportStatus.Cancelled)
                return Results.Conflict(new { error = $"Cannot submit report in status {report.Status}." });

            // Rule 10: Pages 1 & 2 (Sections A, B, C, D) always required
            var missing = new List<string>();
            if (report.Location is null) missing.Add("Section A (Location)");
            if (report.Vehicles.Count == 0) missing.Add("Section B (Vehicles)");
            if (!report.Persons.Any(p => p.Role == PersonRole.Driver)) missing.Add("Section C (Driver)");
            if (report.Environment is null) missing.Add("Section D (Environment)");

            var hasInjuredOrFatal = report.Persons.Any(p => p.InjurySeverityCode is "1" or "2" or "3");
            var hasPedestrian = report.Persons.Any(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist);
            var hasDangerousGoods = report.Vehicles.Any(v => v.DangerousGoods?.DangerousGoodsCarriedCode == "1");

            // Rule 11: Fatal/Injured/Pedestrian/DG requires Contributory Factors
            if ((hasInjuredOrFatal || hasPedestrian || hasDangerousGoods) && report.ContributoryFactors.Count == 0)
                missing.Add("Section F (Contributory Factors required by CR1 Rule 11)");

            if (missing.Count > 0)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["MissingSections"] = [.. missing] });

            var isCitizen = !currentUser.IsInRole("Officer") && !currentUser.IsInRole("DistrictAdmin") && !currentUser.IsInRole("NationalAdmin");
            report.Submit(userId, report.Persons.Any(p => p.InjurySeverityCode == "1"), isCitizen);

            // Rule 28: Auto-create Cross-Station Transfer if reported outside occurred jurisdiction
            if (report.ReportedAtOfficeId.HasValue && report.OccurredAtStationId.HasValue &&
                report.ReportedAtOfficeId != report.OccurredAtStationId)
            {
                await transferRepo.AddAsync(new StationTransfer(
                    Guid.NewGuid(), report.Id, report.ReportedAtOfficeId.Value, report.OccurredAtStationId.Value), ct);
            }

            await auditRepo.AddAsync(new AuditLog(
                Guid.NewGuid(), report.Id, userId, "Submitted",
                $"{{\"chocorEscalation\":{report.RequiresChocorEscalation.ToString().ToLowerInvariant()}}}"), ct);

            await uow.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                report.Id,
                report.MarsId,
                status = report.Status.ToString(),
                report.SubmittedAtUtc,
                report.RequiresOfficerVerification,
                report.RequiresChocorEscalation
            });
        });
    }

    private static async Task<(CrashReport? Report, IResult? Error)> LoadEditableReportAsync(
        Guid id, ICurrentUserContext currentUser, IRepository<CrashReport, Guid> repo, CancellationToken ct)
    {
        if (currentUser.UserId is null) return (null, Results.Unauthorized());
        var report = await repo.FirstOrDefaultAsync(new CrashReportDetailSpec(id, trackChanges: true), ct);
        if (report is null) return (null, Results.NotFound());
        if (!CrashReportEndpoints.CanAccessReport(report, currentUser)) return (null, Results.Forbid());
        if (report.Status is CrashReportStatus.Submitted or CrashReportStatus.Expired or CrashReportStatus.Cancelled)
            return (null, Results.Conflict(new { error = $"Report is locked in status {report.Status}." }));

        return (report, null);
    }

    private static CrashPerson MapPerson(Guid reportId, Guid? vehicleId, PersonItemDto dto)
    {
        var person = new CrashPerson
        {
            Id = Guid.NewGuid(),
            CrashReportId = reportId,
            CrashVehicleId = vehicleId,
            Role = dto.Role,
            PartyCode = dto.PartyCode.ToUpperInvariant(),
            SeatingPositionCode = dto.SeatingPositionCode,
            IdType = dto.IdType,
            IdNumber = dto.IdNumber,
            Age = dto.Age,
            CountryOfOrigin = dto.CountryOfOrigin?.ToUpperInvariant(),
            Nationality = dto.Nationality?.ToUpperInvariant(),
            Surname = dto.Surname?.ToUpperInvariant(),
            Initials = dto.Initials?.ToUpperInvariant(),
            FullNames = dto.FullNames?.ToUpperInvariant(),
            ResidentialAddress = dto.ResidentialAddress?.ToUpperInvariant(),
            CellPhone = dto.CellPhone,
            OtherPhone = dto.OtherPhone,
            WorkAddress = dto.WorkAddress?.ToUpperInvariant(),
            PopulationGroupCode = dto.PopulationGroupCode,
            GenderCode = dto.GenderCode,
            InjurySeverityCode = dto.InjurySeverityCode,
            AmbulanceAndHospital = dto.AmbulanceAndHospital?.ToUpperInvariant(),
            SeatbeltHelmetCode = dto.SeatbeltHelmetCode,
            ChildRestraintCode = dto.ChildRestraintCode,
            AlcoholSuspectedCode = dto.AlcoholSuspectedCode,
            AlcoholTestCode = dto.AlcoholTestCode,
            DrugSuspectedCode = dto.DrugSuspectedCode,
            DrugTestCode = dto.DrugTestCode
        };

        if (dto.DriverLicence is not null)
        {
            person.DriverLicence = new DriverLicenceInfo
            {
                Id = Guid.NewGuid(),
                CrashPersonId = person.Id,
                LicenceType = dto.DriverLicence.LicenceType,
                LicenceNumber = dto.DriverLicence.LicenceNumber?.ToUpperInvariant(),
                IssueDate = dto.DriverLicence.IssueDate,
                LicenceCode = dto.DriverLicence.LicenceCode,
                PrPdCode = dto.DriverLicence.PrPdCode,
                PrPdExpiryDate = dto.DriverLicence.PrPdExpiryDate
            };
        }

        if (dto.PedestrianDetails is not null)
        {
            person.PedestrianDetails = new PedestrianInfo
            {
                Id = Guid.NewGuid(),
                CrashPersonId = person.Id,
                PositionCode = dto.PedestrianDetails.PositionCode,
                LocationCode = dto.PedestrianDetails.LocationCode,
                ManoeuvreCode = dto.PedestrianDetails.ManoeuvreCode,
                ActionCode = dto.PedestrianDetails.ActionCode,
                ClothingColourCode = dto.PedestrianDetails.ClothingColourCode,
                PedestrianManoeuvreCode = dto.PedestrianDetails.PedestrianManoeuvreCode
            };
        }

        return person;
    }

    private static async Task RecordAuditAndSaveAsync(
        CrashReport report, SectionCode section, Guid userId,
        IRepository<AuditLog, Guid> auditRepo, IUnitOfWork uow, CancellationToken ct)
    {
        await auditRepo.AddAsync(new AuditLog(Guid.NewGuid(), report.Id, userId, $"Section{section}Saved"), ct);
        await uow.SaveChangesAsync(ct);
    }
}