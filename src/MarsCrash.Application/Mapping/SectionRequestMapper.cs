using MarsCrash.Application.Common;
using MarsCrash.Application.Contracts;
using MarsCrash.Domain.CrashReports;
using Riok.Mapperly.Abstractions;

namespace MarsCrash.Application.Mapping;


[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Source)]
public static partial class SectionRequestMapper
{
    // Section A
    [MapperIgnoreSource(nameof(SaveSectionALocationRequest.ProvinceId))]
    [MapperIgnoreSource(nameof(SaveSectionALocationRequest.CompassDirection))]
    [MapperIgnoreTarget(nameof(CrashLocation.CompassDirection))]
    [MapperIgnoreTarget(nameof(CrashLocation.CapturingNumber))]
    public static partial void ApplyTo(SaveSectionALocationRequest source, CrashLocation target);

    // Section B
    [MapperIgnoreSource(nameof(VehicleItemDto.DamageZoneCodes))]
    [MapperIgnoreSource(nameof(VehicleItemDto.DangerousGoods))]
    [MapperIgnoreSource(nameof(VehicleItemDto.SpecialFunctionOther))]
    [MapperIgnoreSource(nameof(VehicleItemDto.ManoeuvreOther))]
    [MapperIgnoreTarget(nameof(CrashVehicle.DamageZones))]
    [MapperIgnoreTarget(nameof(CrashVehicle.DangerousGoods))]
    [MapperIgnoreTarget(nameof(CrashVehicle.Occupants))]
    [MapperIgnoreTarget(nameof(CrashVehicle.SpecialFunctionOther))]
    [MapperIgnoreTarget(nameof(CrashVehicle.ManoeuvreOther))]
    [MapperIgnoreTarget(nameof(CrashVehicle.RegistrationCountryOther))]
    public static partial void ApplyTo(VehicleItemDto source, CrashVehicle target);

    public static partial void ApplyTo(DangerousGoodsDto source, CrashDangerousGoods target);

    // Sections C & E
    [MapperIgnoreSource(nameof(PersonItemDto.VehicleLetter))]
    [MapperIgnoreSource(nameof(PersonItemDto.DriverLicence))]
    [MapperIgnoreSource(nameof(PersonItemDto.PedestrianDetails))]
    [MapperIgnoreSource(nameof(PersonItemDto.OtherPhoneType))]
    [MapperIgnoreSource(nameof(PersonItemDto.AnyPassengersOrPedestrians))]
    [MapperIgnoreTarget(nameof(CrashPerson.DriverLicence))]
    [MapperIgnoreTarget(nameof(CrashPerson.PedestrianDetails))]
    [MapperIgnoreTarget(nameof(CrashPerson.OtherPhoneType))]
    [MapperIgnoreTarget(nameof(CrashPerson.AnyPassengersOrPedestrians))]
    [MapProperty(nameof(PersonItemDto.IdType), nameof(CrashPerson.IdType), Use = nameof(KeepCase))]
    public static partial void ApplyTo(PersonItemDto source, CrashPerson target);

    [MapperIgnoreSource(nameof(DriverLicenceDto.LicenceCodeOther))]
    [MapperIgnoreTarget(nameof(DriverLicenceInfo.LicenceCodeOther))]
    public static partial void ApplyTo(DriverLicenceDto source, DriverLicenceInfo target);

    [MapperIgnoreSource(nameof(PedestrianDto.ActionOther))]
    [MapperIgnoreSource(nameof(PedestrianDto.ClothingOther))]
    [MapperIgnoreTarget(nameof(PedestrianInfo.ActionOther))]
    [MapperIgnoreTarget(nameof(PedestrianInfo.ClothingOther))]
    public static partial void ApplyTo(PedestrianDto source, PedestrianInfo target);

    // Section D
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.WeatherCodes))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.TrafficControlSpecify))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.RoadSignsOther))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.CrashTypeSpecify))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.RoadFunctionalOther))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.ObstructionOther))]
    [MapperIgnoreSource(nameof(SaveSectionDEnvironmentRequest.WeatherOther))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.WeatherConditions))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.AccidentSketchBlobKey))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.TrafficControlSpecify))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.RoadSignsOther))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.CrashTypeSpecify))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.RoadFunctionalOther))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.ObstructionOther))]
    [MapperIgnoreTarget(nameof(CrashEnvironment.WeatherOther))]
    [MapProperty(nameof(SaveSectionDEnvironmentRequest.BriefDescription), nameof(CrashEnvironment.BriefDescription), Use = nameof(KeepCase))]
    public static partial void ApplyTo(SaveSectionDEnvironmentRequest source, CrashEnvironment target);

    // Section F
    public static partial void ApplyTo(FactorItemDto source, CrashContributoryFactor target);

    [MapperIgnoreSource(nameof(WitnessItemDto.OtherPhoneType))]
    [MapperIgnoreTarget(nameof(CrashWitness.OtherPhoneType))]
    [MapProperty(nameof(WitnessItemDto.IdType), nameof(CrashWitness.IdType), Use = nameof(KeepCase))]
    public static partial void ApplyTo(WitnessItemDto source, CrashWitness target);

    // Section G
    [MapperIgnoreSource(nameof(SaveSectionGOfficialRequest.CapturingNumber))]
    [MapperIgnoreSource(nameof(SaveSectionGOfficialRequest.DateStamp))]
    [MapperIgnoreSource(nameof(SaveSectionGOfficialRequest.CompletedDate))]
    [MapperIgnoreSource(nameof(SaveSectionGOfficialRequest.CompletedTime))]
    [MapperIgnoreTarget(nameof(CrashOfficialReview.OfficialDateStampUtc))]
    [MapperIgnoreTarget(nameof(CrashOfficialReview.CompletedAtUtc))]
    [MapperIgnoreTarget(nameof(CrashOfficialReview.InspectedSignatureBlobKey))]
    [MapperIgnoreTarget(nameof(CrashOfficialReview.CompletedBySignatureBlobKey))]
    [MapProperty(nameof(SaveSectionGOfficialRequest.InspectedComments), nameof(CrashOfficialReview.InspectedComments), Use = nameof(KeepCase))]
    public static partial void ApplyTo(SaveSectionGOfficialRequest source, CrashOfficialReview target);

    // CR1 text rules, applied to every string Mapperly copies.
    [UserMapping(Default = true)]
    private static string? ToFormText(string? value) => CrFormat.Upper(value);

    [UserMapping(Default = true)]
    private static string ToFormTextRequired(string value) => value.Trim().ToUpperInvariant();

    [UserMapping(Default = false)]
    private static string? KeepCase(string? value) => CrFormat.Trimmed(value);
}
