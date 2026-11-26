using FluentValidation;
using MarsCrash.Application.Contracts;
using MarsCrash.Application.Common;

namespace MarsCrash.Application.Validation;

// Lenient by design: a CR1 is saved section by section as a draft, so blanks are allowed.
// These rules stop impossible values (bad dates, codes, IDs, oversized text), not incomplete ones.

public sealed class CreateCrashReportRequestValidator : AbstractValidator<CreateCrashReportRequest>
{
    public CreateCrashReportRequestValidator()
    {
        RuleFor(x => x.ProvinceId).InclusiveBetween(1, 9).WithMessage("Province must be 1–9 as printed on the CR1.");
        RuleFor(x => x.PaperBookBarcode).OptionalText(40);
    }
}

public sealed class CancelCrashReportRequestValidator : AbstractValidator<CancelCrashReportRequest>
{
    public CancelCrashReportRequestValidator() =>
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).WithMessage("Give a reason of at least 5 characters (Rule 31).").MaximumLength(500);
}

// ───────────── A · Location ─────────────
public sealed class SaveSectionALocationRequestValidator : AbstractValidator<SaveSectionALocationRequest>
{
    private static readonly string[] Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public SaveSectionALocationRequestValidator()
    {
        RuleFor(x => x.CrashDate)
            .Must(d => d != default).WithMessage("Enter the crash date.")
            .Must(d => d >= new DateOnly(2000, 1, 1)).WithMessage("Crash date is too far in the past.")
            .Must(d => d <= ValidationRules.TodaySast).WithMessage("Crash date cannot be in the future.");
        RuleFor(x => x.NumberOfVehiclesInvolved).InclusiveBetween(0, 99);
        RuleFor(x => x.SpeedLimitKmh).InclusiveBetween(0, 200).When(x => x.SpeedLimitKmh is not null);
        RuleFor(x => x.ProvinceId).InclusiveBetween(1, 9).When(x => x.ProvinceId is not null);
        RuleFor(x => x.GpsX).InclusiveBetween(-180m, 180m).When(x => x.GpsX is not null).WithMessage("X co-ordinate (longitude) must be −180…180.");
        RuleFor(x => x.GpsY).InclusiveBetween(-90m, 90m).When(x => x.GpsY is not null).WithMessage("Y co-ordinate (latitude) must be −90…90.");
        RuleFor(x => x.FormOfCurrent).InclusiveBetween(1, 99).When(x => x.FormOfCurrent is not null);
        RuleFor(x => x.FormOfTotal).InclusiveBetween(1, 99).When(x => x.FormOfTotal is not null);
        RuleFor(x => x).Must(x => x.FormOfCurrent <= x.FormOfTotal)
            .When(x => x.FormOfCurrent is not null && x.FormOfTotal is not null)
            .WithName("FormOfCurrent").WithMessage("\"Form … of …\": the form number cannot be more than the total.");
        RuleFor(x => x.NoOfAppendices).InclusiveBetween(0, 99).When(x => x.NoOfAppendices is not null);
        RuleFor(x => x.RuralApproxKm).InclusiveBetween(0m, 999m).When(x => x.RuralApproxKm is not null);
        RuleFor(x => x.CompassDirection)
            .Must(v => string.IsNullOrWhiteSpace(v) || Compass.Contains(v.Trim().ToUpperInvariant()))
            .WithMessage("Compass direction must be N, NE, E, SE, S, SW, W or NW.");

        RuleFor(x => x.SapsArea).OptionalText(120);
        RuleFor(x => x.CasNumber).OptionalText(30);
        RuleFor(x => x.CrNumber).OptionalText(30);
        RuleFor(x => x.IncidentReportNumber).OptionalText(30);
        RuleFor(x => x.RoadNumber).OptionalText(20);
        RuleFor(x => x.KmMarkerNumber).OptionalText(20);
        RuleForEach(x => new[] { x.StreetOrRoadName, x.IntersectionWith, x.Suburb, x.CityOrTown, x.RuralFromDescription,
                x.TownAtIntersection, x.TownOrBetween, x.BetweenTowns, x.RuralAtIntersection, x.RuralFromPoint,
                x.RuralMarkerRoadSection, x.RuralMarkerKm, x.RuralNextCityTown })
            .MaximumLength(200).OverridePropertyName("Location").WithMessage("Location text must be 200 characters or fewer.");
    }
}

// ───────────── B · Vehicles ─────────────
public sealed class SaveSectionBVehiclesRequestValidator : AbstractValidator<SaveSectionBVehiclesRequest>
{
    public SaveSectionBVehiclesRequestValidator()
    {
        RuleFor(x => x.Vehicles).NotNull();
        RuleFor(x => x.Vehicles)
            .Must(v => v.Select(x => x.VehicleLetter?.Trim().ToUpperInvariant()).Distinct().Count() == v.Count)
            .When(x => x.Vehicles is not null).WithMessage("Each vehicle needs its own letter (A, B, C …).");
        RuleForEach(x => x.Vehicles).SetValidator(new VehicleItemValidator());
    }
}

public sealed class VehicleItemValidator : AbstractValidator<VehicleItemDto>
{
    public VehicleItemValidator()
    {
        RuleFor(x => x.VehicleLetter).NotEmpty().Matches("^[A-Za-z]$").WithMessage("Vehicle letter must be a single letter A–Z.");
        RuleFor(x => x.VinNumber).OptionalText(17);
        RuleFor(x => x.LicenceAndDiscNumber).OptionalText(60);
        RuleFor(x => x.ColourAndMake).OptionalText(80);
        RuleFor(x => x.Model).OptionalText(80);
        RuleFor(x => x.TrailerLicenceNumbers).OptionalText(60);
        RuleFor(x => x.BreakdownCompanyDetails).OptionalText(300);
        RuleFor(x => x.SpecialObservationComment).OptionalText(500);
        RuleFor(x => x.VehicleTypeOther).OptionalText(100);
        RuleFor(x => x.SpecialFunctionOther).OptionalText(100);
        RuleFor(x => x.ManoeuvreOther).OptionalText(100);
        foreach (var code in new Func<VehicleItemDto, string?>[] {
            v => v.VehicleTypeCode, v => v.RegistrationCountryCode, v => v.SpecialFunctionCode, v => v.CarriedPassengersForRewardCode,
            v => v.DriverLicenceFitsVehicleCode, v => v.PrivateOrBusinessUseCode, v => v.PositionBeforeCrashCode, v => v.ManoeuvreCode,
            v => v.RoadSegmentGradeCode, v => v.TyreBurstObservedCode, v => v.VehicleLightsConditionCode })
            RuleFor(v => code(v)).OptionalCode().OverridePropertyName("Code");
        RuleFor(x => x.DamageZoneCodes).NotNull();
        RuleForEach(x => x.DamageZoneCodes)
            .Must(z => int.TryParse(z, out var n) && n is >= 1 and <= 21).WithMessage("Damage zone must be 1–21.");
        When(x => x.DangerousGoods is not null, () =>
        {
            RuleFor(x => x.DangerousGoods!.UnNumber).OptionalText(10);
            RuleFor(x => x.DangerousGoods!.CompanyName).OptionalText(150);
            RuleFor(x => x.DangerousGoods!.EmergencyServicesActivated).OptionalText(150);
        });
    }
}

// ───────────── C and E · Persons ─────────────
public sealed class SaveSectionCPersonsRequestValidator : AbstractValidator<SaveSectionCPersonsRequest>
{
    public SaveSectionCPersonsRequestValidator()
    {
        RuleFor(x => x.Persons).NotNull();
        RuleFor(x => x.Persons)
            .Must(p => p.GroupBy(x => (x.Role, Code: x.PartyCode?.Trim().ToUpperInvariant())).All(g => g.Count() == 1))
            .When(x => x.Persons is not null).WithMessage("Each person needs their own party code (A, B … / 1, 2 … / P, Q …).");
        RuleForEach(x => x.Persons).SetValidator(new PersonItemValidator());
    }
}

public sealed class PersonItemValidator : AbstractValidator<PersonItemDto>
{
    public PersonItemValidator()
    {
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.PartyCode).NotEmpty().MaximumLength(3);
        RuleFor(x => x.VehicleLetter).Matches("^[A-Za-z]$").When(x => !string.IsNullOrWhiteSpace(x.VehicleLetter))
            .WithMessage("Vehicle letter must be a single letter A–Z.");
        RuleFor(x => x.Age).InclusiveBetween(0, 120).When(x => x.Age is not null);
        RuleFor(x => x.IdNumber)
            .Must(v => ValidationRules.IsSaIdNumber(v!.Trim()))
            .When(x => ValidationRules.IsSaIdType(x.IdType) && !string.IsNullOrWhiteSpace(x.IdNumber))
            .WithMessage("SA ID numbers have 13 digits and a valid check digit.");
        RuleFor(x => x.IdNumber).OptionalText(30);
        RuleFor(x => x.Surname).OptionalText(100);
        RuleFor(x => x.Initials).OptionalText(10);
        RuleFor(x => x.FullNames).OptionalText(150);
        RuleFor(x => x.ResidentialAddress).OptionalText(300);
        RuleFor(x => x.WorkAddress).OptionalText(300);
        RuleFor(x => x.AmbulanceAndHospital).OptionalText(300);
        RuleFor(x => x.CellPhone).OptionalText(20);
        RuleFor(x => x.OtherPhone).OptionalText(20);
        RuleFor(x => x.OtherPhoneType)
            .Must(v => string.IsNullOrWhiteSpace(v) || v.Trim().ToUpperInvariant() is "H" or "W" or "O")
            .WithMessage("Other phone type must be H (home), W (work) or O (other).");
        foreach (var code in new Func<PersonItemDto, string?>[] {
            p => p.SeatingPositionCode, p => p.PopulationGroupCode, p => p.GenderCode, p => p.InjurySeverityCode,
            p => p.SeatbeltHelmetCode, p => p.ChildRestraintCode, p => p.AlcoholSuspectedCode, p => p.AlcoholTestCode,
            p => p.DrugSuspectedCode, p => p.DrugTestCode })
            RuleFor(p => code(p)).OptionalCode().OverridePropertyName("Code");

        When(x => x.DriverLicence is not null, () =>
        {
            RuleFor(x => x.DriverLicence!.LicenceType).IsInEnum();
            RuleFor(x => x.DriverLicence!.LicenceNumber).OptionalText(30);
            RuleFor(x => x.DriverLicence!.IssueDate).Must(d => d <= ValidationRules.TodaySast)
                .When(x => x.DriverLicence!.IssueDate is not null).WithMessage("Licence issue date cannot be in the future.");
        });
    }
}

// ───────────── D · Environment ─────────────
public sealed class SaveSectionDEnvironmentRequestValidator : AbstractValidator<SaveSectionDEnvironmentRequest>
{
    public SaveSectionDEnvironmentRequestValidator()
    {
        RuleFor(x => x.WeatherCodes).NotNull();
        RuleForEach(x => x.WeatherCodes).OptionalCode();
        RuleFor(x => x.BriefDescription).OptionalText(4000);
        foreach (var text in new Func<SaveSectionDEnvironmentRequest, string?>[] {
            d => d.TrafficControlSpecify, d => d.RoadSignsOther, d => d.CrashTypeSpecify, d => d.RoadFunctionalOther, d => d.ObstructionOther, d => d.WeatherOther })
            RuleFor(d => text(d)).OptionalText(200).OverridePropertyName("Specify");
    }
}

// ───────────── F · Factors and witnesses ─────────────
public sealed class SaveSectionFFactorsWitnessesRequestValidator : AbstractValidator<SaveSectionFFactorsWitnessesRequest>
{
    public SaveSectionFFactorsWitnessesRequestValidator()
    {
        RuleFor(x => x.Factors).NotNull();
        RuleFor(x => x.Witnesses).NotNull();
        RuleFor(x => x.Factors).Must(f => f.Count(x => x.IsMajorFactor) <= 1)
            .When(x => x.Factors is not null).WithMessage("Encircle only ONE major contributory factor.");
        RuleForEach(x => x.Factors).ChildRules(f =>
        {
            f.RuleFor(x => x.Category).IsInEnum();
            f.RuleFor(x => x.FactorCode).NotEmpty().MaximumLength(40);
            f.RuleFor(x => x.OtherSpecify).OptionalText(200);
        });
        RuleForEach(x => x.Witnesses).ChildRules(w =>
        {
            w.RuleFor(x => x.SurnameAndInitials).NotEmpty().WithMessage("Each witness needs a surname and initials.").MaximumLength(120);
            w.RuleFor(x => x.IdNumber)
                .Must(v => ValidationRules.IsSaIdNumber(v!.Trim()))
                .When(x => ValidationRules.IsSaIdType(x.IdType) && !string.IsNullOrWhiteSpace(x.IdNumber))
                .WithMessage("SA ID numbers have 13 digits and a valid check digit.");
            w.RuleFor(x => x.WorkOrContactAddress).OptionalText(300);
            w.RuleFor(x => x.PostalCode).OptionalText(10);
            w.RuleFor(x => x.CellOrOtherPhone).OptionalText(20);
            w.RuleFor(x => x.OtherPhone).OptionalText(20);
        });
    }
}

// ───────────── G · Official use ─────────────
public sealed class SaveSectionGOfficialRequestValidator : AbstractValidator<SaveSectionGOfficialRequest>
{
    public SaveSectionGOfficialRequestValidator()
    {
        foreach (var text in new Func<SaveSectionGOfficialRequest, string?>[] {
            g => g.OccurredObNumber, g => g.OccurredAccidentRegisterNo, g => g.OccurredSapsCasNo, g => g.CapturingNumber,
            g => g.InspectedByInitials, g => g.InspectedByRank, g => g.InspectedByServiceNumber,
            g => g.ReportedObNumber, g => g.CompletedByInitials, g => g.CompletedByRank, g => g.CompletedByServiceNumber })
            RuleFor(g => text(g)).OptionalText(40).OverridePropertyName("Official");
        foreach (var text in new Func<SaveSectionGOfficialRequest, string?>[] {
            g => g.OccurredDepartmentName, g => g.InspectedBySurname, g => g.ReportedDepartmentName, g => g.CompletedByRole, g => g.CompletedBySurname })
            RuleFor(g => text(g)).OptionalText(120).OverridePropertyName("Official");
        RuleFor(x => x.InspectedComments).OptionalText(1000);
        RuleFor(x => x.DateStamp).Must(d => d <= ValidationRules.TodaySast).When(x => x.DateStamp is not null)
            .WithMessage("Date stamp cannot be in the future.");
        RuleFor(x => x.CompletedDate).Must(d => d <= ValidationRules.TodaySast).When(x => x.CompletedDate is not null)
            .WithMessage("Completed date cannot be in the future.");
    }
}

// ───────────── Admin: user office assignment ─────────────
public sealed class AssignUserOfficeRequestValidator : AbstractValidator<AssignUserOfficeRequest>
{
    public AssignUserOfficeRequestValidator()
    {
        RuleFor(x => x.Role).Must(r => Roles.Assignable.Contains(r)).WithMessage("Choose a role: Citizen, Officer, DistrictAdmin or NationalAdmin.");
        // A missing or unknown level used to be stored as 0, which no screen understands.
        RuleFor(x => x.ScopeLevel).Must(s => Enum.IsDefined(s)).WithMessage("Choose a scope: Station, District, Provincial or National.");
    }
}

// ───────────── Admin: report review ─────────────
public sealed class ReturnForReworkRequestValidator : AbstractValidator<ReturnForReworkRequest>
{
    public ReturnForReworkRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Say what needs fixing: the submitter sees this.")
            .MaximumLength(1000);
        RuleForEach(x => x.Notes).ChildRules(n =>
        {
            n.RuleFor(x => x.Note).MaximumLength(1000);
            n.RuleFor(x => x.Section).IsInEnum().When(x => x.Section.HasValue);
        });
        RuleFor(x => x.Notes).Must(n => n is null || n.Count <= 20).WithMessage("At most 20 section notes.");
    }
}

// ───────────── Admin: authority offices ─────────────
public sealed class SaveOfficeRequestValidator : AbstractValidator<SaveOfficeRequest>
{
    public SaveOfficeRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.OfficeType).Must(t => t is "Saps" or "Mmt" or "saps" or "mmt").WithMessage("Office type must be Saps or Mmt.");
        RuleFor(x => x.DistrictId).NotEmpty().WithMessage("Choose the municipality the office is in.");
        RuleFor(x => x.Latitude).InclusiveBetween(-35.2, -22.0).When(x => x.Latitude is not null).WithMessage("Latitude must be inside South Africa (−35.2 … −22.0).");
        RuleFor(x => x.Longitude).InclusiveBetween(16.3, 33.0).When(x => x.Longitude is not null).WithMessage("Longitude must be inside South Africa (16.3 … 33.0).");
        RuleFor(x => x.StationCode).MaximumLength(30).Matches("^[A-Za-z0-9-]+$").When(x => !string.IsNullOrWhiteSpace(x.StationCode))
            .WithMessage("Station code may only contain letters, digits and dashes.");
    }
}
