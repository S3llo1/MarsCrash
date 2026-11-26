using System.Text.Json.Serialization;

namespace MarsCrash.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<OtpChannel>))]
public enum OtpChannel : byte { Email = 1, Sms = 2 }

[JsonConverter(typeof(JsonStringEnumConverter<OtpPurpose>))]
public enum OtpPurpose : byte { RegistrationActivation = 1, PopiaAccountRecovery = 2, PasswordReset = 3, PasswordlessLogin = 4, LoginVerification = 5 }

[JsonConverter(typeof(JsonStringEnumConverter<OfficeType>))]
public enum OfficeType : byte { Saps = 1, Mmt = 2, Rtmc = 3 }

[JsonConverter(typeof(JsonStringEnumConverter<UserScopeLevel>))]
public enum UserScopeLevel : byte { Station = 1, District = 2, Provincial = 3, National = 4 }

[JsonConverter(typeof(JsonStringEnumConverter<CrashReportStatus>))]
public enum CrashReportStatus : byte
{
    New = 0,
    Incomplete = 1,
    Submitted = 2,
    Expired = 3,
    Cancelled = 4,
    /// <summary>Sent back by a reviewer: the submitter fixes what the review notes list and submits again.</summary>
    Returned = 5,
    /// <summary>Reviewed and accepted: final and locked.</summary>
    Verified = 6
}

[JsonConverter(typeof(JsonStringEnumConverter<SectionCode>))]
public enum SectionCode : byte { A = 1, B = 2, C = 3, D = 4, E = 5, F = 6, G = 7 }

[JsonConverter(typeof(JsonStringEnumConverter<PersonRole>))]
public enum PersonRole : byte { Driver = 1, Passenger = 2, Pedestrian = 3, Bicyclist = 4 }

[JsonConverter(typeof(JsonStringEnumConverter<DriverLicenceType>))]
public enum DriverLicenceType : byte { None = 0, Dl = 1, Ll = 2 }

[JsonConverter(typeof(JsonStringEnumConverter<ContributoryFactorCategory>))]
public enum ContributoryFactorCategory : byte { Human = 1, Vehicle = 2, RoadEnvironmental = 3 }

[JsonConverter(typeof(JsonStringEnumConverter<AttachmentCategory>))]
public enum AttachmentCategory : byte
{
    ScannedCr1Report = 1,
    AppendixSheet = 2,
    AccidentSketch = 3,
    VehicleDamagePhoto = 4,
    LicenceOrIdCopy = 5,
    CertifiedCopy = 6,
    InspectedBySignature = 7,   // CR1 page 4 "Inspected by" signature (officials only)
    CompletedBySignature = 8,   // CR1 page 4 "Completed by" signature (officials only)
    Other = 99
}

[JsonConverter(typeof(JsonStringEnumConverter<AttachmentReviewStatus>))]
public enum AttachmentReviewStatus : byte { PendingReview = 0, Verified = 1, Rejected = 2 }

[JsonConverter(typeof(JsonStringEnumConverter<TransferStatus>))]
public enum TransferStatus : byte { Pending = 0, Accepted = 1, Rejected = 2 }