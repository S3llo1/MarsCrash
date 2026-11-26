using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Contracts;

// ───────────── Requests ─────────────

/// <param name="ClientReportId">Id made on the phone. Makes create idempotent for offline sync retries.</param>
public sealed record CreateCrashReportRequest(
    int ProvinceId,
    Guid? DistrictId,
    Guid? OccurredAtStationId,
    Guid? ReportedAtOfficeId,
    string? PaperBookBarcode,
    Guid? ClientReportId = null,
    Guid? SuggestedStationId = null);

public sealed record CancelCrashReportRequest(string Reason);

/// <summary>GET /api/crash-reports query. PageSize 15, 25 or 50 in the UI; the API accepts 1–100.</summary>
/// <param name="Sort">created (default), updated, marsId or status.</param>
/// <param name="Desc">Newest / Z first when true (default).</param>
/// <param name="Mine">Only reports the user captured.</param>
public sealed record CrashReportListQuery(
    int Page = 1, int PageSize = 25, CrashReportStatus? Status = null, string? Search = null,
    string? Sort = null, bool Desc = true, bool Mine = false);

// ───────────── Responses ─────────────

public sealed record CrashReportListItemResponse(
    int RowNumber,
    Guid Id,
    string ReporterIdNumber,
    DateTimeOffset CreatedAtUtc,
    string MarsId,
    string? PaperBookBarcode,
    string Status,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    int SavedSections,
    int TotalSections);

/// <summary>Counts per status across everything the user may see (unaffected by paging), for KPI tiles and tabs.</summary>
public sealed record ReportCountsResponse(int All, int New, int Incomplete, int Submitted, int Expired, int Cancelled, int ExpiringWithin24h, int Returned = 0, int Verified = 0);

/// <summary>One page of reports plus the counts. RowNumber is the position across all pages.</summary>
public sealed record CrashReportPageResponse(IReadOnlyList<CrashReportListItemResponse> Items, int Page, int PageSize, int Total, ReportCountsResponse Counts);

public sealed record SectionStateResponse(string Section, bool IsSaved, DateTimeOffset? LastSavedAtUtc);

public sealed record CrashReportCreatedResponse(
    Guid Id,
    string MarsId,
    string Status,
    DateTimeOffset? ExpiresAtUtc,
    IReadOnlyList<SectionStateResponse> Sections);

public sealed record CrashReportCancelledResponse(Guid Id, string MarsId, string Status, string? CancelledReason);

public sealed record CrashReportSubmittedResponse(
    Guid Id,
    string MarsId,
    string Status,
    DateTimeOffset? SubmittedAtUtc,
    bool RequiresOfficerVerification,
    bool RequiresChocorEscalation);

public sealed record SectionSavedResponse(string Section, string Status, DateTimeOffset? UpdatedAtUtc);

public sealed record PdfFile(byte[] Content, string FileName);
public sealed record CsvFile(byte[] Content, string FileName, int Rows);

/// <summary>
/// Full report for the capture screens. Property names match the entities the API used to return,
/// so the web and mobile clients keep working; internal fields (blob keys, hashes, row versions) are gone.
/// </summary>
public sealed class CrashReportDetailResponse
{
    public Guid Id { get; init; }
    public string MarsId { get; init; } = "";
    public string? PaperBookBarcode { get; init; }
    public string ReporterIdNumber { get; init; } = "";
    public string Status { get; init; } = "";
    public int ProvinceId { get; init; }
    public Guid? DistrictId { get; init; }
    public Guid? OccurredAtStationId { get; init; }
    public Guid? ReportedAtOfficeId { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? UpdatedAtUtc { get; init; }
    public DateTimeOffset? SubmittedAtUtc { get; init; }
    public DateTimeOffset? CancelledAtUtc { get; init; }
    public string? CancelledReason { get; init; }
    public bool RequiresOfficerVerification { get; init; }
    public bool RequiresChocorEscalation { get; init; }

    // Review: who submitted, which round, and what the reviewer asked to fix (all rounds).
    public bool SubmittedByCitizen { get; init; }
    public int ReviewRound { get; init; }
    public DateTimeOffset? ReturnedAtUtc { get; init; }
    public string? ReturnReason { get; init; }
    public DateTimeOffset? VerifiedAtUtc { get; init; }
    public bool IsReworkOverdue { get; init; }
    public IReadOnlyList<ReviewNoteDto> ReviewNotes { get; init; } = [];

    public IReadOnlyList<SectionStateResponse> SectionProgress { get; set; } = [];
    public LocationDto? Location { get; init; }
    public EnvironmentDto? Environment { get; init; }
    public IReadOnlyList<VehicleDto> Vehicles { get; init; } = [];
    public IReadOnlyList<PersonDto> Persons { get; init; } = [];
    public IReadOnlyList<ContributoryFactorDto> ContributoryFactors { get; init; } = [];
    public IReadOnlyList<WitnessDto> Witnesses { get; init; } = [];
    public OfficialReviewDto? OfficialReview { get; init; }
    public IReadOnlyList<AttachmentDto> Attachments { get; set; } = [];

    /// <summary>What still stops submission (CR1 Rules 10 and 11); empty when the report can be submitted.</summary>
    public IReadOnlyList<SubmitBlockerResponse> SubmitBlockers { get; set; } = [];
}

/// <param name="Section">Section code to open (A–G).</param>
/// <param name="Label">As returned in the MissingSections submit error.</param>
/// <param name="Hint">What the officer has to do.</param>
public sealed record SubmitBlockerResponse(string Section, string Label, string Hint);

public sealed class LocationDto
{
    public string? SapsArea { get; init; }
    public string? CasNumber { get; init; }
    public string? CrNumber { get; init; }
    public string? IncidentReportNumber { get; init; }
    public string? CapturingNumber { get; init; }
    public DateOnly CrashDate { get; init; }
    public TimeOnly CrashTime { get; init; }
    public int NumberOfVehiclesInvolved { get; init; }
    public bool IsBuiltUpArea { get; init; }
    public int? SpeedLimitKmh { get; init; }
    public string? RoadNumber { get; init; }
    public string? KmMarkerNumber { get; init; }
    public string? StreetOrRoadName { get; init; }
    public string? IntersectionWith { get; init; }
    public string? Suburb { get; init; }
    public string? CityOrTown { get; init; }
    public string? RuralFromDescription { get; init; }
    public decimal? GpsX { get; init; }
    public decimal? GpsY { get; init; }
    public int? FormOfCurrent { get; init; }
    public int? FormOfTotal { get; init; }
    public int? NoOfAppendices { get; init; }
    public string? TownAtIntersection { get; init; }
    public string? TownOrBetween { get; init; }
    public string? BetweenTowns { get; init; }
    public string? RuralAtIntersection { get; init; }
    public decimal? RuralApproxKm { get; init; }
    public string? CompassDirection { get; init; }
    public string? RuralFromPoint { get; init; }
    public string? RuralMarkerRoadSection { get; init; }
    public string? RuralMarkerKm { get; init; }
    public string? RuralNextCityTown { get; init; }
}

public sealed class VehicleDto
{
    public Guid Id { get; init; }
    public string VehicleLetter { get; init; } = "";
    public string? VehicleTypeCode { get; init; }
    public string? VehicleTypeOther { get; init; }
    public string? RegistrationCountryCode { get; init; }
    public string? RegistrationCountryOther { get; init; }
    public string? LicenceAndDiscNumber { get; init; }
    public string? ColourAndMake { get; init; }
    public string? Model { get; init; }
    public string? VinNumber { get; init; }
    public string? TrailerLicenceNumbers { get; init; }
    public string? SpecialFunctionCode { get; init; }
    public string? SpecialFunctionOther { get; init; }
    public string? CarriedPassengersForRewardCode { get; init; }
    public string? DriverLicenceFitsVehicleCode { get; init; }
    public string? PrivateOrBusinessUseCode { get; init; }
    public string? BreakdownCompanyDetails { get; init; }
    public string? PositionBeforeCrashCode { get; init; }
    public string? ManoeuvreCode { get; init; }
    public string? ManoeuvreOther { get; init; }
    public string? RoadSegmentGradeCode { get; init; }
    public string? TyreBurstObservedCode { get; init; }
    public string? VehicleLightsConditionCode { get; init; }
    public string? SpecialObservationComment { get; init; }
    public IReadOnlyList<VehicleDamageDto> DamageZones { get; init; } = [];
    public DangerousGoodsDto? DangerousGoods { get; init; }
}

public sealed record VehicleDamageDto(string DamageZoneCode);

public sealed class PersonDto
{
    public Guid Id { get; init; }
    public Guid? CrashVehicleId { get; init; }
    public PersonRole Role { get; init; }
    public string PartyCode { get; init; } = "";
    public string? SeatingPositionCode { get; init; }
    public string? IdType { get; init; }
    public string? IdNumber { get; init; }
    public int? Age { get; init; }
    public string? CountryOfOrigin { get; init; }
    public string? Nationality { get; init; }
    public string? Surname { get; init; }
    public string? Initials { get; init; }
    public string? FullNames { get; init; }
    public string? ResidentialAddress { get; init; }
    public string? CellPhone { get; init; }
    public string? OtherPhone { get; init; }
    public string? OtherPhoneType { get; init; }
    public string? WorkAddress { get; init; }
    public string? PopulationGroupCode { get; init; }
    public string? GenderCode { get; init; }
    public string? InjurySeverityCode { get; init; }
    public string? AmbulanceAndHospital { get; init; }
    public string? SeatbeltHelmetCode { get; init; }
    public string? ChildRestraintCode { get; init; }
    public string? AlcoholSuspectedCode { get; init; }
    public string? AlcoholTestCode { get; init; }
    public string? DrugSuspectedCode { get; init; }
    public string? DrugTestCode { get; init; }
    public bool? AnyPassengersOrPedestrians { get; init; }
    public DriverLicenceDto? DriverLicence { get; init; }
    public PedestrianDto? PedestrianDetails { get; init; }
}

public sealed class EnvironmentDto
{
    public string? TrafficControlTypeCode { get; init; }
    public string? TrafficControlSpecify { get; init; }
    public string? RoadSignsConditionCode { get; init; }
    public string? RoadSignsOther { get; init; }
    public string? RoadMarkingVisibilityCode { get; init; }
    public string? CrashTypeCode { get; init; }
    public string? CrashTypeSpecify { get; init; }
    public bool IsHitAndRun { get; init; }
    public string? RoadFunctionalClassCode { get; init; }
    public string? RoadFunctionalOther { get; init; }
    public string? JunctionTypeCode { get; init; }
    public string? RoadLayoutCode { get; init; }
    public string? RoadSurfaceTypeCode { get; init; }
    public string? RoadSurfaceQualityCode { get; init; }
    public string? RoadSurfaceConditionCode { get; init; }
    public string? LightConditionCode { get; init; }
    public string? ObstructionCode { get; init; }
    public string? ObstructionOther { get; init; }
    public string? OvertakingControlCode { get; init; }
    public string? WeatherOther { get; init; }
    public string? BriefDescription { get; init; }
    public IReadOnlyList<WeatherConditionDto> WeatherConditions { get; init; } = [];
}

public sealed record WeatherConditionDto(string WeatherCode, string? OtherSpecify);

public sealed record ContributoryFactorDto(ContributoryFactorCategory Category, string FactorCode, bool IsMajorFactor, string? OtherSpecify);

public sealed class WitnessDto
{
    public string SurnameAndInitials { get; init; } = "";
    public string? IdType { get; init; }
    public string? IdNumber { get; init; }
    public string? WorkOrContactAddress { get; init; }
    public string? PostalCode { get; init; }
    public string? CellOrOtherPhone { get; init; }
    public string? OtherPhone { get; init; }
    public string? OtherPhoneType { get; init; }
}

public sealed class OfficialReviewDto
{
    public string? OccurredObNumber { get; init; }
    public string? OccurredAccidentRegisterNo { get; init; }
    public string? OccurredSapsCasNo { get; init; }
    public string? OccurredDepartmentName { get; init; }
    public DateTimeOffset? OfficialDateStampUtc { get; init; }
    public string? InspectedByInitials { get; init; }
    public string? InspectedByRank { get; init; }
    public string? InspectedBySurname { get; init; }
    public string? InspectedByServiceNumber { get; init; }
    public string? InspectedComments { get; init; }
    public string? ReportedDepartmentName { get; init; }
    public string? ReportedObNumber { get; init; }
    public string? CompletedByRole { get; init; }
    public string? CompletedByInitials { get; init; }
    public string? CompletedByRank { get; init; }
    public string? CompletedBySurname { get; init; }
    public string? CompletedByServiceNumber { get; init; }
    public DateTimeOffset? CompletedAtUtc { get; init; }
}

public sealed record AttachmentDto(
    Guid Id,
    string Category,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    string ReviewStatus,
    string? RejectionReason,
    DateTimeOffset CreatedAtUtc);
