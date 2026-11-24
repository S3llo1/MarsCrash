namespace MarsCrash.Domain.Common;

public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAtUtc { get; }
}

public abstract class EntityBase<TKey> where TKey : notnull
{
    public TKey Id { get; init; } = default!;
}

public abstract class AuditableEntity<TKey> : EntityBase<TKey>, ISoftDeletable
    where TKey : notnull
{
    public DateTimeOffset CreatedAtUtc { get; protected set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedByUserId { get; protected set; }
    public DateTimeOffset? UpdatedAtUtc { get; protected set; }
    public Guid? UpdatedByUserId { get; protected set; }
    public bool IsDeleted { get; protected set; }
    public DateTimeOffset? DeletedAtUtc { get; protected set; }

    public void Touch(Guid? userId = null)
    {
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (userId.HasValue) UpdatedByUserId = userId;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        DeletedAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed record Result<T>(bool IsSuccess, T? Value, string? ErrorCode, string? ErrorMessage)
{
    public static Result<T> Success(T value) => new(true, value, null, null);
    public static Result<T> Failure(string code, string message) => new(false, default, code, message);
}