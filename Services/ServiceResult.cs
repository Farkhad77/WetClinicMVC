namespace WetClinicMVC.Services;

/// <summary>Why an operation failed. MVC, REST API and MCP map this to their own error style (e.g. HTTP 404/409).</summary>
public enum ServiceErrorKind
{
    None = 0,
    Validation,
    NotFound,
    Forbidden,
    Conflict
}

/// <summary>
/// Result of a service operation. Services do not throw for expected business-rule failures
/// (e.g. "time slot is taken"); they return a failed result with human-readable messages,
/// so MVC, REST API and MCP can all report the same reason.
/// </summary>
public class ServiceResult
{
    public IReadOnlyList<string> Errors { get; }
    public ServiceErrorKind Kind { get; }
    public bool Succeeded => Errors.Count == 0;

    protected ServiceResult(IEnumerable<string> errors, ServiceErrorKind kind)
    {
        Errors = errors.ToList();
        Kind = Errors.Count == 0 ? ServiceErrorKind.None : kind;
    }

    public static ServiceResult Success() => new(Enumerable.Empty<string>(), ServiceErrorKind.None);
    public static ServiceResult Failure(params string[] errors) => new(errors, ServiceErrorKind.Validation);
    public static ServiceResult Failure(IEnumerable<string> errors) => new(errors, ServiceErrorKind.Validation);
    public static ServiceResult Failure(ServiceErrorKind kind, params string[] errors) => new(errors, kind);
    public static ServiceResult NotFound(string message) => new(new[] { message }, ServiceErrorKind.NotFound);
    public static ServiceResult Forbidden(string message) => new(new[] { message }, ServiceErrorKind.Forbidden);
    public static ServiceResult Conflict(string message) => new(new[] { message }, ServiceErrorKind.Conflict);
}

public class ServiceResult<T> : ServiceResult
{
    public T? Value { get; }

    private ServiceResult(T? value, IEnumerable<string> errors, ServiceErrorKind kind) : base(errors, kind)
        => Value = value;

    public static ServiceResult<T> Success(T value) => new(value, Enumerable.Empty<string>(), ServiceErrorKind.None);
    public new static ServiceResult<T> Failure(params string[] errors) => new(default, errors, ServiceErrorKind.Validation);
    public new static ServiceResult<T> Failure(IEnumerable<string> errors) => new(default, errors, ServiceErrorKind.Validation);
    public new static ServiceResult<T> Failure(ServiceErrorKind kind, params string[] errors) => new(default, errors, kind);
    public new static ServiceResult<T> NotFound(string message) => new(default, new[] { message }, ServiceErrorKind.NotFound);
    public new static ServiceResult<T> Forbidden(string message) => new(default, new[] { message }, ServiceErrorKind.Forbidden);
    public new static ServiceResult<T> Conflict(string message) => new(default, new[] { message }, ServiceErrorKind.Conflict);

    /// <summary>Carries a failed non-generic result over (same errors, same kind).</summary>
    public static ServiceResult<T> From(ServiceResult failed) => new(default, failed.Errors, failed.Kind);
}
