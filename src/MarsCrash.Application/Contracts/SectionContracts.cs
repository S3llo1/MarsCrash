using MarsCrash.Domain.Enums;

namespace MarsCrash.Application.Contracts;

public sealed record SaveSectionALocationRequest(
    string? SapsArea, string? CasNumber, string? CrNumber, string? IncidentReportNumber,
    DateOnly CrashDate, TimeOnly CrashTime, int NumberOfVehiclesInvolved,
    bool IsBuiltUpArea, int? SpeedLimitKmh, string? RoadNumber, string? KmMarkerNumber,
    string? StreetOrRoadName, string? IntersectionWith, string? Suburb, string? CityOrTown,
    string? RuralFromDescription, decimal? GpsX, decimal? GpsY,
    int? ProvinceId = null, int? FormOfCurrent = null, int? FormOfTotal = null, int? NoOfAppendices = null,
    string? TownAtIntersection = null, string? TownOrBetween = null, string? BetweenTowns = null,
    string? RuralAtIntersection = null, decimal? RuralApproxKm = null, string? CompassDirection = null,
    string? RuralFromPoint = null, string? RuralMarkerRoadSection = null, string? RuralMarkerKm = null,
    string? RuralNextCityTown = null);

public sealed record VehicleItemDto(
    string VehicleLetter, string? VehicleTypeCode, string? VehicleTypeOther,
    string? RegistrationCountryCode, string? LicenceAndDiscNumber, string? ColourAndMake,
    string? Model, string? VinNumber, string? TrailerLicenceNumbers, string? SpecialFunctionCode,
    string? CarriedPassengersForRewardCode, string? DriverLicenceFitsVehicleCode,
    string? PrivateOrBusinessUseCode, string? BreakdownCompanyDetails,
    string? PositionBeforeCrashCode, string? ManoeuvreCode, string? RoadSegmentGradeCode,
    string? TyreBurstObservedCode, string? VehicleLightsConditionCode, string? SpecialObservationComment,
    List<string> DamageZoneCodes,
    DangerousGoodsDto? DangerousGoods,
    string? SpecialFunctionOther = null, string? ManoeuvreOther = null);

/// <summary>Request and response share this shape.</summary>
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
    DriverLicenceDto? DriverLicence, PedestrianDto? PedestrianDetails,
    string? OtherPhoneType = null, bool? AnyPassengersOrPedestrians = null);

/// <summary>Request and response share this shape.</summary>
public sealed record DriverLicenceDto(
    DriverLicenceType LicenceType, string? LicenceNumber, DateOnly? IssueDate,
    string? LicenceCode, string? PrPdCode, DateOnly? PrPdExpiryDate, string? LicenceCodeOther = null);

/// <summary>Request and response share this shape.</summary>
public sealed record PedestrianDto(
    string? PositionCode, string? LocationCode, string? ManoeuvreCode,
    string? ActionCode, string? ClothingColourCode, string? PedestrianManoeuvreCode,
    string? ActionOther = null, string? ClothingOther = null);

public sealed record SaveSectionCPersonsRequest(List<PersonItemDto> Persons);

public sealed record SaveSectionDEnvironmentRequest(
    string? TrafficControlTypeCode, string? RoadSignsConditionCode, string? RoadMarkingVisibilityCode,
    string? CrashTypeCode, bool IsHitAndRun, string? RoadFunctionalClassCode, string? JunctionTypeCode,
    string? RoadLayoutCode, string? RoadSurfaceTypeCode, string? RoadSurfaceQualityCode,
    string? RoadSurfaceConditionCode, string? LightConditionCode, string? ObstructionCode,
    string? OvertakingControlCode, string? BriefDescription, List<string> WeatherCodes,
    string? TrafficControlSpecify = null, string? RoadSignsOther = null, string? CrashTypeSpecify = null,
    string? RoadFunctionalOther = null, string? ObstructionOther = null, string? WeatherOther = null);

public sealed record FactorItemDto(ContributoryFactorCategory Category, string FactorCode, bool IsMajorFactor, string? OtherSpecify);

public sealed record WitnessItemDto(
    string SurnameAndInitials, string? IdType, string? IdNumber, string? WorkOrContactAddress, string? CellOrOtherPhone,
    string? PostalCode = null, string? OtherPhone = null, string? OtherPhoneType = null);

public sealed record SaveSectionFFactorsWitnessesRequest(List<FactorItemDto> Factors, List<WitnessItemDto> Witnesses);

public sealed record SaveSectionGOfficialRequest(
    string? OccurredObNumber, string? OccurredAccidentRegisterNo, string? OccurredSapsCasNo,
    string? OccurredDepartmentName, string? CapturingNumber,
    string? InspectedByInitials, string? InspectedByRank, string? InspectedBySurname,
    string? InspectedByServiceNumber, string? InspectedComments,
    string? ReportedDepartmentName, string? ReportedObNumber, string? CompletedByRole,
    string? CompletedByInitials, string? CompletedByRank, string? CompletedBySurname,
    string? CompletedByServiceNumber,
    DateOnly? DateStamp = null, DateOnly? CompletedDate = null, TimeOnly? CompletedTime = null);
