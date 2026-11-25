using MarsCrash.Application.Abstractions;
using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Mapping;
using MarsCrash.Domain.CrashReports;
using MarsCrash.Domain.Enums;
using static MarsCrash.Application.Common.CrFormat;

namespace MarsCrash.Application.CrashReports;

public interface ICrashSectionService
{
    Task<ServiceResult<SectionSavedResponse>> SaveLocationAsync(Guid id, SaveSectionALocationRequest req, CancellationToken ct);
    Task<ServiceResult<SectionSavedResponse>> SaveVehiclesAsync(Guid id, SaveSectionBVehiclesRequest req, CancellationToken ct);
    Task<ServiceResult<SectionSavedResponse>> SavePersonsAsync(Guid id, SaveSectionCPersonsRequest req, bool pedestrians, CancellationToken ct);
    Task<ServiceResult<SectionSavedResponse>> SaveEnvironmentAsync(Guid id, SaveSectionDEnvironmentRequest req, CancellationToken ct);
    Task<ServiceResult<SectionSavedResponse>> SaveFactorsAsync(Guid id, SaveSectionFFactorsWitnessesRequest req, CancellationToken ct);
    Task<ServiceResult<SectionSavedResponse>> SaveOfficialAsync(Guid id, SaveSectionGOfficialRequest req, CancellationToken ct);
    Task<ServiceResult<CrashReportSubmittedResponse>> SubmitAsync(Guid id, CancellationToken ct);
}

/// <summary>CR1 sections A–G and submit. Mapping is Mapperly's; the CR1 rules live here.</summary>
public sealed class CrashSectionService(
    ICurrentUserContext user,
    IReportAccess access,
    IRepository<CrashLocation, Guid> locations,
    IRepository<CrashVehicle, Guid> vehicles,
    IRepository<CrashVehicleDamage, Guid> damages,
    IRepository<CrashPerson, Guid> persons,
    IRepository<CrashEnvironment, Guid> environments,
    IRepository<CrashWeatherCondition, Guid> weather,
    IRepository<CrashContributoryFactor, Guid> factors,
    IRepository<CrashWitness, Guid> witnesses,
    IRepository<CrashOfficialReview, Guid> reviews,
    IRepository<StationTransfer, Guid> transfers,
    IAuditTrail audit,
    IUnitOfWork uow) : ICrashSectionService
{
    // ───────────── A · Location ─────────────
    public Task<ServiceResult<SectionSavedResponse>> SaveLocationAsync(Guid id, SaveSectionALocationRequest req, CancellationToken ct) =>
        SaveAsync(id, SectionCode.A, async report =>
        {
            // "Prov:" tick on page 1; the MARS ID prefix stays as issued.
            if (req.ProvinceId is int provinceId && provinceId != report.ProvinceId)
            {
                if (provinceId is < 1 or > 9) return "Province must be 1–9 as printed on the CR1.";
                report.AssignJurisdiction(provinceId, report.DistrictId, report.OccurredAtStationId, report.ReportedAtOfficeId);
            }

            var loc = report.Location;
            if (loc is null)
            {
                loc = new CrashLocation { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await locations.AddAsync(loc, ct);
            }

            SectionRequestMapper.ApplyTo(req, loc);
            loc.CompassDirection = CompassDirection(req.CompassDirection);
            return null;
        }, ct);

    // ───────────── B · Vehicles ─────────────
    public Task<ServiceResult<SectionSavedResponse>> SaveVehiclesAsync(Guid id, SaveSectionBVehiclesRequest req, CancellationToken ct) =>
        SaveAsync(id, SectionCode.B, async report =>
        {
            var letters = req.Vehicles.Select(v => v.VehicleLetter.Trim().ToUpperInvariant()).ToList();
            if (letters.Count != letters.Distinct().Count()) return "Each vehicle letter may appear only once.";

            foreach (var dto in req.Vehicles)
            {
                var letter = dto.VehicleLetter.Trim().ToUpperInvariant();
                var vehicle = report.Vehicles.FirstOrDefault(v => v.VehicleLetter == letter);
                if (vehicle is null)
                {
                    vehicle = new CrashVehicle { Id = Guid.NewGuid(), CrashReportId = report.Id };
                    await vehicles.AddAsync(vehicle, ct);
                }

                SectionRequestMapper.ApplyTo(dto, vehicle);
                vehicle.VehicleLetter = letter;
                vehicle.SpecialFunctionOther = SpecifyWhen(dto.SpecialFunctionCode is "98" or "99", dto.SpecialFunctionOther);
                vehicle.ManoeuvreOther = SpecifyWhen(dto.ManoeuvreCode == "99", dto.ManoeuvreOther);

                foreach (var old in vehicle.DamageZones.ToList()) damages.Remove(old);
                foreach (var code in dto.DamageZoneCodes.Distinct())
                    await damages.AddAsync(new CrashVehicleDamage { Id = Guid.NewGuid(), CrashVehicleId = vehicle.Id, DamageZoneCode = code }, ct);

                if (dto.DangerousGoods is not null)
                {
                    vehicle.DangerousGoods ??= new CrashDangerousGoods { Id = Guid.NewGuid(), CrashVehicleId = vehicle.Id };
                    SectionRequestMapper.ApplyTo(dto.DangerousGoods, vehicle.DangerousGoods);
                }
            }

            // Vehicles left out of the request were deleted on the form. Unlink their people first
            // (the FK is NoAction), then remove; damage and dangerous goods cascade.
            foreach (var removed in report.Vehicles.Where(v => !letters.Contains(v.VehicleLetter)).ToList())
            {
                foreach (var p in report.Persons.Where(p => p.CrashVehicleId == removed.Id)) p.CrashVehicleId = null;
                vehicles.Remove(removed);
            }
            return null;
        }, ct);

    // ───────────── C & E · People ─────────────
    public Task<ServiceResult<SectionSavedResponse>> SavePersonsAsync(Guid id, SaveSectionCPersonsRequest req, bool pedestrians, CancellationToken ct) =>
        SaveAsync(id, pedestrians ? SectionCode.E : SectionCode.C, async report =>
        {
            static bool IsPedestrianSide(PersonRole r) => r is PersonRole.Pedestrian or PersonRole.Bicyclist;

            foreach (var old in report.Persons.Where(p => IsPedestrianSide(p.Role) == pedestrians).ToList())
                persons.Remove(old);

            var vehicleByLetter = report.Vehicles.ToDictionary(v => v.VehicleLetter, v => v.Id, StringComparer.OrdinalIgnoreCase);

            foreach (var dto in req.Persons.Where(p => IsPedestrianSide(p.Role) == pedestrians))
            {
                var person = new CrashPerson { Id = Guid.NewGuid(), CrashReportId = report.Id };
                SectionRequestMapper.ApplyTo(dto, person);
                person.CrashVehicleId = !pedestrians && !string.IsNullOrWhiteSpace(dto.VehicleLetter)
                    && vehicleByLetter.TryGetValue(dto.VehicleLetter.Trim(), out var vid) ? vid : null;
                person.OtherPhoneType = PhoneType(dto.OtherPhoneType);
                person.AnyPassengersOrPedestrians = dto.Role == PersonRole.Driver ? dto.AnyPassengersOrPedestrians : null;

                if (dto.DriverLicence is not null)
                {
                    person.DriverLicence = new DriverLicenceInfo { Id = Guid.NewGuid(), CrashPersonId = person.Id };
                    SectionRequestMapper.ApplyTo(dto.DriverLicence, person.DriverLicence);
                    person.DriverLicence.LicenceCodeOther = Upper(dto.DriverLicence.LicenceCodeOther);
                }

                if (dto.PedestrianDetails is { } ped)
                {
                    person.PedestrianDetails = new PedestrianInfo { Id = Guid.NewGuid(), CrashPersonId = person.Id };
                    SectionRequestMapper.ApplyTo(ped, person.PedestrianDetails);
                    person.PedestrianDetails.ActionOther = SpecifyWhen(ped.ActionCode == "98", ped.ActionOther);
                    person.PedestrianDetails.ClothingOther = SpecifyWhen(ped.ClothingColourCode == "98", ped.ClothingOther);
                }

                await persons.AddAsync(person, ct);
            }
            return null;
        }, ct);

    // ───────────── D · Environment ─────────────
    public Task<ServiceResult<SectionSavedResponse>> SaveEnvironmentAsync(Guid id, SaveSectionDEnvironmentRequest req, CancellationToken ct) =>
        SaveAsync(id, SectionCode.D, async report =>
        {
            var env = report.Environment;
            if (env is null)
            {
                env = new CrashEnvironment { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await environments.AddAsync(env, ct);
            }

            SectionRequestMapper.ApplyTo(req, env);
            env.TrafficControlSpecify = SpecifyWhen(req.TrafficControlTypeCode == "12", req.TrafficControlSpecify);
            env.RoadSignsOther = SpecifyWhen(req.RoadSignsConditionCode == "98", req.RoadSignsOther);
            env.CrashTypeSpecify = SpecifyWhen(req.CrashTypeCode is "11" or "12", req.CrashTypeSpecify);
            env.RoadFunctionalOther = SpecifyWhen(req.RoadFunctionalClassCode == "98", req.RoadFunctionalOther);
            env.ObstructionOther = SpecifyWhen(req.ObstructionCode == "98", req.ObstructionOther);
            env.WeatherOther = SpecifyWhen(req.WeatherCodes.Contains("98"), req.WeatherOther);

            foreach (var old in env.WeatherConditions.ToList()) weather.Remove(old);
            foreach (var code in req.WeatherCodes.Distinct())
                await weather.AddAsync(new CrashWeatherCondition { Id = Guid.NewGuid(), CrashEnvironmentId = env.Id, WeatherCode = code }, ct);
            return null;
        }, ct);

    // ───────────── F · Factors & witnesses ─────────────
    public Task<ServiceResult<SectionSavedResponse>> SaveFactorsAsync(Guid id, SaveSectionFFactorsWitnessesRequest req, CancellationToken ct)
    {
        if (req.Factors.Count(f => f.IsMajorFactor) > 1)
            return Task.FromResult(ServiceResult<SectionSavedResponse>.Invalid("CR1 Rule: Only ONE Major Contributory Factor may be encircled."));

        return SaveAsync(id, SectionCode.F, async report =>
        {
            foreach (var old in report.ContributoryFactors.ToList()) factors.Remove(old);
            foreach (var old in report.Witnesses.ToList()) witnesses.Remove(old);

            foreach (var dto in req.Factors)
            {
                var factor = new CrashContributoryFactor { Id = Guid.NewGuid(), CrashReportId = report.Id };
                SectionRequestMapper.ApplyTo(dto, factor);
                await factors.AddAsync(factor, ct);
            }

            foreach (var dto in req.Witnesses.Where(w => !string.IsNullOrWhiteSpace(w.SurnameAndInitials)))
            {
                var witness = new CrashWitness { Id = Guid.NewGuid(), CrashReportId = report.Id };
                SectionRequestMapper.ApplyTo(dto, witness);
                witness.OtherPhoneType = PhoneType(dto.OtherPhoneType);
                await witnesses.AddAsync(witness, ct);
            }
            return null;
        }, ct);
    }

    // ───────────── G · Official use ─────────────
    // Officials may complete G even after submission, as before: no editable check.
    public Task<ServiceResult<SectionSavedResponse>> SaveOfficialAsync(Guid id, SaveSectionGOfficialRequest req, CancellationToken ct) =>
        SaveAsync(id, SectionCode.G, async report =>
        {
            var rev = report.OfficialReview;
            if (rev is null)
            {
                rev = new CrashOfficialReview { Id = Guid.NewGuid(), CrashReportId = report.Id };
                await reviews.AddAsync(rev, ct);
            }

            SectionRequestMapper.ApplyTo(req, rev);
            rev.OfficialDateStampUtc = SastStamp(req.DateStamp);
            rev.CompletedAtUtc = SastStamp(req.CompletedDate, req.CompletedTime);

            if (report.Location is not null && Upper(req.CapturingNumber) is { } capturing)
                report.Location.CapturingNumber = capturing;
            return null;
        }, ct, requireEditable: false);

    // ───────────── Submit ─────────────
    public async Task<ServiceResult<CrashReportSubmittedResponse>> SubmitAsync(Guid id, CancellationToken ct)
    {
        var loaded = await access.LoadAsync(id, track: true, requireEditable: true, ct);
        if (!loaded.IsSuccess) return loaded.As<CrashReportSubmittedResponse>();
        var report = loaded.Value!;
        var userId = user.UserId!.Value;

        var missing = MissingSections(report);
        if (missing.Count > 0)
            return ServiceResult<CrashReportSubmittedResponse>.Invalid(new Dictionary<string, string[]> { ["MissingSections"] = [.. missing] });

        report.Submit(userId, report.Persons.Any(p => p.InjurySeverityCode == "1"), !access.IsOfficial);

        // Rule 28: reported outside the occurred jurisdiction -> cross-station transfer.
        if (report.ReportedAtOfficeId is Guid from && report.OccurredAtStationId is Guid to && from != to)
            await transfers.AddAsync(new StationTransfer(Guid.NewGuid(), report.Id, from, to), ct);

        await audit.RecordAsync(report.Id, userId, "Submitted", new { chocorEscalation = report.RequiresChocorEscalation }, ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<CrashReportSubmittedResponse>.Ok(new CrashReportSubmittedResponse(
            report.Id, report.MarsId, report.Status.ToString(), report.SubmittedAtUtc,
            report.RequiresOfficerVerification, report.RequiresChocorEscalation));
    }

    /// <summary>CR1 Rules 10 and 11.</summary>
    public static List<string> MissingSections(CrashReport report)
    {
        var missing = new List<string>();
        // Rule 10: pages 1 & 2 (A–D) are always required.
        if (report.Location is null) missing.Add("Section A (Location)");
        if (report.Vehicles.Count == 0) missing.Add("Section B (Vehicles)");
        if (!report.Persons.Any(p => p.Role == PersonRole.Driver)) missing.Add("Section C (Driver)");
        if (report.Environment is null) missing.Add("Section D (Environment)");

        // Rule 11: injury, pedestrian or dangerous goods -> contributory factors required.
        var injured = report.Persons.Any(p => p.InjurySeverityCode is "1" or "2" or "3");
        var pedestrian = report.Persons.Any(p => p.Role is PersonRole.Pedestrian or PersonRole.Bicyclist);
        var dangerousGoods = report.Vehicles.Any(v => v.DangerousGoods?.DangerousGoodsCarriedCode == "1");
        if ((injured || pedestrian || dangerousGoods) && report.ContributoryFactors.Count == 0)
            missing.Add("Section F (Contributory Factors required by CR1 Rule 11)");
        return missing;
    }

    /// <summary>
    /// Shared section pipeline: load + access/lock check, apply (returns an error message or null),
    /// mark saved, audit, save.
    /// </summary>
    private async Task<ServiceResult<SectionSavedResponse>> SaveAsync(
        Guid id, SectionCode section, Func<CrashReport, Task<string?>> apply, CancellationToken ct, bool requireEditable = true)
    {
        var loaded = await access.LoadAsync(id, track: true, requireEditable, ct);
        if (!loaded.IsSuccess) return loaded.As<SectionSavedResponse>();
        var report = loaded.Value!;

        var error = await apply(report);
        if (error is not null) return ServiceResult<SectionSavedResponse>.Invalid(error);

        var userId = user.UserId!.Value;
        report.MarkSectionSaved(section, userId);
        await audit.RecordAsync(report.Id, userId, $"Section{section}Saved", ct: ct);
        await uow.SaveChangesAsync(ct);

        return ServiceResult<SectionSavedResponse>.Ok(CrashReportResponseMapper.ToSectionSaved(report, section.ToString()));
    }
}
