namespace BookNPlay.Application.Common.Results;

public enum ServiceErrorType
{
    None,
    NotFound,
    Conflict,
    BusinessRule
}

/// <summary>Outcome of a service call. Controllers map the error type to an HTTP status.</summary>
public sealed record ServiceResult<T>
{
    public T? Value { get; init; }
    public ServiceErrorType ErrorType { get; init; }
    public string? Error { get; init; }
    public bool IsSuccess => ErrorType == ServiceErrorType.None;

    public static ServiceResult<T> Ok(T value) => new() { Value = value };
    public static ServiceResult<T> NotFound(string error) => new() { ErrorType = ServiceErrorType.NotFound, Error = error };
    public static ServiceResult<T> Conflict(string error) => new() { ErrorType = ServiceErrorType.Conflict, Error = error };
    public static ServiceResult<T> BusinessRule(string error) => new() { ErrorType = ServiceErrorType.BusinessRule, Error = error };
}