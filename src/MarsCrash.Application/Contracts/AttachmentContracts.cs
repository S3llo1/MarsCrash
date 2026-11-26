namespace MarsCrash.Application.Contracts;

public sealed record AttachmentUploadedResponse(
    Guid Id, string Category, string OriginalFileName, long FileSizeBytes, string? Sha256Hash, string ReviewStatus);

public sealed record AttachmentUpload(Stream Content, string FileName, long Length);

public sealed record AttachmentFile(Stream Content, string ContentType, string FileName);
