namespace Rockpedia.Application.Common;

public enum UseCaseStatus
{
    Succeeded,
    NotFound,
    ValidationFailed,
    Conflict,
    Forbidden,
}

/// <summary>Typed use-case outcome; expected failures are values, not exceptions.</summary>
public sealed record UseCaseResult<T>(UseCaseStatus Status, T? Value, string? Error)
{
    public bool IsSuccess => Status == UseCaseStatus.Succeeded;

    public static UseCaseResult<T> Success(T value) =>
        new(UseCaseStatus.Succeeded, value, null);

    public static UseCaseResult<T> NotFound(string error) =>
        new(UseCaseStatus.NotFound, default, error);

    public static UseCaseResult<T> ValidationFailed(string error) =>
        new(UseCaseStatus.ValidationFailed, default, error);

    public static UseCaseResult<T> Conflict(string error) =>
        new(UseCaseStatus.Conflict, default, error);

    public static UseCaseResult<T> Forbidden(string error) =>
        new(UseCaseStatus.Forbidden, default, error);
}

/// <summary>Raised by persistence when optimistic concurrency detects a stale write.</summary>
public sealed class ConcurrencyConflictException(string message) : Exception(message);

/// <summary>Raised by persistence when a uniqueness constraint rejects a write.</summary>
public sealed class CatalogConflictException(string message) : Exception(message);
