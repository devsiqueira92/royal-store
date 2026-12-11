namespace RoyalStore.Domain.Common;

public readonly struct Error
{
    public string Code { get; }
    public string Message { get; }
    public ErrorType Type { get; }

    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Unexpected);

    private Error(string code, string message, ErrorType type)
    {
        Code = code;
        Message = message;
        Type = type;
    }

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static Error Unexpected(string code, string message) => new(code, message, ErrorType.Unexpected);
    public static Error RateLimit(string code, string message) => new(code, message, ErrorType.RateLimit);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    /// <summary>Same code and type, new message — e.g. to say which entry of a list failed.</summary>
    public Error WithMessage(string message) => new(Code, message, Type);
}
