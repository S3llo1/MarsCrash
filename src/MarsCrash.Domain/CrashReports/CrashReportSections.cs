using MarsCrash.Domain.Common;
using MarsCrash.Domain.Enums;

namespace MarsCrash.Domain.CrashReports;

// SECTION A: CR1 Page 1 Top (Header & Crash Location)
public sealed class CrashLocation : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public string? SapsArea { get; set; }
    public string? CasNumber { get; set; }
    public string? CrNumber { get; set; }
    public string? IncidentReportNumber { get; set; }
    public string? CapturingNumber { get; set; }
    public DateOnly CrashDate { get; set; }
    public TimeOnly CrashTime { get; set; }
    public int NumberOfVehiclesInvolved { get; set; }
    public bool IsBuiltUpArea { get; set; }
    public int? SpeedLimitKmh { get; set; }
    public string? RoadNumber { get; set; }
    public string? KmMarkerNumber { get; set; }
    public string? StreetOrRoadName { get; set; }
    public string? IntersectionWith { get; set; }
    public string? Suburb { get; set; }
    public string? CityOrTown { get; set; }
    public string? RuralFromDescription { get; set; }
    public decimal? GpsX { get; set; }
    public decimal? GpsY { get; set; }

    // CR1 header: "Form _ of _" and number of appendices
    public int? FormOfCurrent { get; set; }
    public int? FormOfTotal { get; set; }
    public int? NoOfAppendices { get; set; }

    // Town/city block
    public string? TownAtIntersection { get; set; }
    public string? TownOrBetween { get; set; }
    public string? BetweenTowns { get; set; }

    // Rural block: "approx. __ km N/S/E/W from __", km marker, next city/town
    public string? RuralAtIntersection { get; set; }
    public decimal? RuralApproxKm { get; set; }
    public string? CompassDirection { get; set; } // N, NE, E, SE, S, SW, W, NW
    public string? RuralFromPoint { get; set; }
    public string? RuralMarkerRoadSection { get; set; }
    public string? RuralMarkerKm { get; set; }
    public string? RuralNextCityTown { get; set; }
}

// SECTION B: CR1 Page 1, 2 & 4 Vehicles (1-to-Many)
public sealed class CrashVehicle : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public string VehicleLetter { get; set; } = "A"; // A, B, C...
    public string? VehicleTypeCode { get; set; }     // 01..21, 98
    public string? VehicleTypeOther { get; set; }
    public string? RegistrationCountryCode { get; set; }
    public string? RegistrationCountryOther { get; set; }
    public string? LicenceAndDiscNumber { get; set; }
    public string? ColourAndMake { get; set; }
    public string? Model { get; set; }
    public string? VinNumber { get; set; }
    public string? TrailerLicenceNumbers { get; set; }
    public string? SpecialFunctionCode { get; set; }
    public string? CarriedPassengersForRewardCode { get; set; }
    public string? DriverLicenceFitsVehicleCode { get; set; }
    public string? PrivateOrBusinessUseCode { get; set; }
    public string? BreakdownCompanyDetails { get; set; }
    public string? PositionBeforeCrashCode { get; set; }
    public string? ManoeuvreCode { get; set; }
    public string? RoadSegmentGradeCode { get; set; }
    public string? TyreBurstObservedCode { get; set; }
    public string? VehicleLightsConditionCode { get; set; }
    public string? SpecialObservationComment { get; set; }
    public string? SpecialFunctionOther { get; set; } // when SpecialFunctionCode = 98/99
    public string? ManoeuvreOther { get; set; }       // when ManoeuvreCode = 98/99

    public ICollection<CrashVehicleDamage> DamageZones { get; set; } = [];
    public CrashDangerousGoods? DangerousGoods { get; set; }
    public ICollection<CrashPerson> Occupants { get; set; } = [];
}

public sealed class CrashVehicleDamage : EntityBase<Guid>
{
    public Guid CrashVehicleId { get; set; }
    public string DamageZoneCode { get; set; } = string.Empty; // 1..21
}

public sealed class CrashDangerousGoods : EntityBase<Guid>
{
    public Guid CrashVehicleId { get; set; }
    public string? DangerousGoodsCarriedCode { get; set; }
    public string? SpillageObservedCode { get; set; }
    public string? VapourObservedCode { get; set; }
    public string? PlacardDisplayedCode { get; set; }
    public string? UnNumber { get; set; }
    public string? CompanyName { get; set; }
    public string? EmergencyServicesActivated { get; set; }
}

// SECTION C & E: Drivers, Passengers & Pedestrians (1-to-Many)
public sealed class CrashPerson : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public Guid? CrashVehicleId { get; set; } // Null for Pedestrians/Bicyclists
    public PersonRole Role { get; set; }
    public string PartyCode { get; set; } = "A"; // A, B (Drivers) | 1, 2 (Pax) | P, Q (Pedestrians)
    public string? SeatingPositionCode { get; set; }
    public string? IdType { get; set; }
    public string? IdNumber { get; set; }
    public int? Age { get; set; }
    public string? CountryOfOrigin { get; set; }
    public string? Nationality { get; set; }
    public string? Surname { get; set; }
    public string? Initials { get; set; }
    public string? FullNames { get; set; }
    public string? ResidentialAddress { get; set; }
    public string? CellPhone { get; set; }
    public string? OtherPhone { get; set; }
    public string? WorkAddress { get; set; }
    public string? PopulationGroupCode { get; set; }
    public string? GenderCode { get; set; }
    public string? InjurySeverityCode { get; set; } // 1=Fatal, 2=Serious, 3=Slight, 4=No injury
    public string? AmbulanceAndHospital { get; set; }
    public string? SeatbeltHelmetCode { get; set; }
    public string? ChildRestraintCode { get; set; }
    public string? AlcoholSuspectedCode { get; set; }
    public string? AlcoholTestCode { get; set; }
    public string? DrugSuspectedCode { get; set; }
    public string? DrugTestCode { get; set; }
    public string? OtherPhoneType { get; set; }             // H(ome), W(ork), O(ther)
    public bool? AnyPassengersOrPedestrians { get; set; }   // drivers only

    public DriverLicenceInfo? DriverLicence { get; set; }
    public PedestrianInfo? PedestrianDetails { get; set; }
}

public sealed class DriverLicenceInfo : EntityBase<Guid>
{
    public Guid CrashPersonId { get; set; }
    public DriverLicenceType LicenceType { get; set; }
    public string? LicenceNumber { get; set; }
    public DateOnly? IssueDate { get; set; }
    public string? LicenceCode { get; set; } // A1, A, B, EB, C1, C, EC1, EC
    public string? PrPdCode { get; set; }
    public DateOnly? PrPdExpiryDate { get; set; }
    public string? LicenceCodeOther { get; set; }
}

public sealed class PedestrianInfo : EntityBase<Guid>
{
    public Guid CrashPersonId { get; set; }
    public string? PositionCode { get; set; }
    public string? LocationCode { get; set; }
    public string? ManoeuvreCode { get; set; }
    public string? ActionCode { get; set; }
    public string? ClothingColourCode { get; set; }
    public string? PedestrianManoeuvreCode { get; set; }
    public string? ActionOther { get; set; }
    public string? ClothingOther { get; set; }
}

// SECTION D: CR1 Page 2 Environment & Sketch (1-to-1)
public sealed class CrashEnvironment : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public string? TrafficControlTypeCode { get; set; }
    public string? RoadSignsConditionCode { get; set; }
    public string? RoadMarkingVisibilityCode { get; set; }
    public string? CrashTypeCode { get; set; }
    public bool IsHitAndRun { get; set; }
    public string? RoadFunctionalClassCode { get; set; }
    public string? JunctionTypeCode { get; set; }
    public string? RoadLayoutCode { get; set; }
    public string? RoadSurfaceTypeCode { get; set; }
    public string? RoadSurfaceQualityCode { get; set; }
    public string? RoadSurfaceConditionCode { get; set; }
    public string? LightConditionCode { get; set; }
    public string? ObstructionCode { get; set; }
    public string? OvertakingControlCode { get; set; }
    public string? BriefDescription { get; set; }
    public string? AccidentSketchBlobKey { get; set; }

    // "Specify" text for the Other/98/99 options
    public string? TrafficControlSpecify { get; set; }
    public string? RoadSignsOther { get; set; }
    public string? CrashTypeSpecify { get; set; }
    public string? RoadFunctionalOther { get; set; }
    public string? ObstructionOther { get; set; }
    public string? WeatherOther { get; set; }

    public ICollection<CrashWeatherCondition> WeatherConditions { get; set; } = [];
}

public sealed class CrashWeatherCondition : EntityBase<Guid>
{
    public Guid CrashEnvironmentId { get; set; }
    public string WeatherCode { get; set; } = string.Empty; // 1..8, 98, 99
    public string? OtherSpecify { get; set; }
}

// SECTION F: CR1 Page 4 Factors & Witnesses (1-to-Many)
public sealed class CrashContributoryFactor : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public ContributoryFactorCategory Category { get; set; }
    public string FactorCode { get; set; } = string.Empty;
    public bool IsMajorFactor { get; set; } // Rule: encircle ONE Major Factor
    public string? OtherSpecify { get; set; }
}

public sealed class CrashWitness : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public string SurnameAndInitials { get; set; } = string.Empty;
    public string? IdType { get; set; }
    public string? IdNumber { get; set; }
    public string? WorkOrContactAddress { get; set; }
    public string? CellOrOtherPhone { get; set; }
    public string? PostalCode { get; set; }
    public string? OtherPhone { get; set; }
    public string? OtherPhoneType { get; set; } // H(ome), W(ork), O(ther)
}

// SECTION G: CR1 Page 4 Law Enforcement Official Use (1-to-0..1)
public sealed class CrashOfficialReview : EntityBase<Guid>
{
    public Guid CrashReportId { get; set; }
    public string? OccurredObNumber { get; set; }
    public string? OccurredAccidentRegisterNo { get; set; }
    public string? OccurredSapsCasNo { get; set; }
    public string? OccurredDepartmentName { get; set; }
    public DateTimeOffset? OfficialDateStampUtc { get; set; }

    public string? InspectedByInitials { get; set; }
    public string? InspectedByRank { get; set; }
    public string? InspectedBySurname { get; set; }
    public string? InspectedByServiceNumber { get; set; }
    public string? InspectedComments { get; set; }
    public string? InspectedSignatureBlobKey { get; set; }

    public string? ReportedDepartmentName { get; set; }
    public string? ReportedObNumber { get; set; }
    public string? CompletedByRole { get; set; }
    public string? CompletedByInitials { get; set; }
    public string? CompletedByRank { get; set; }
    public string? CompletedBySurname { get; set; }
    public string? CompletedByServiceNumber { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? CompletedBySignatureBlobKey { get; set; }
}