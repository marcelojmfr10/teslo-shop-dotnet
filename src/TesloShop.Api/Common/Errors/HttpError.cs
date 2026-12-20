namespace TesloShop.Api.Common.Errors;

/// <summary>Error HTTP con el mismo formato que las excepciones de Nest: {message, error, statusCode}.</summary>
public class HttpError(int status, IReadOnlyList<string> messages, string? error = null) : Exception(string.Join("; ", messages))
{
    public int Status { get; } = status;
    public IReadOnlyList<string> Messages { get; } = messages;
    public string? ErrorName { get; } = error ?? NameFor(status);

    public static HttpError BadRequest(string message) => new(400, [message]);
    public static HttpError Validation(IReadOnlyList<string> messages) => new(400, messages) { IsValidation = true };
    public static HttpError Unauthorized(string message) => new(401, [message]);
    public static HttpError Forbidden(string message) => new(403, [message]);
    public static HttpError NotFound(string message) => new(404, [message]);
    public static HttpError Internal(string message) => new(500, [message]);

    public static string NameFor(int status) => status switch
    {
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        _ => "Internal Server Error",
    };

    /// <summary>Cuerpo igual al de Nest: message es string si es uno solo, o lista (validación).</summary>
    public object ToBody() => new Dictionary<string, object?>
    {
        ["message"] = IsValidation ? Messages : Messages[0],
        ["error"] = ErrorName,
        ["statusCode"] = Status,
    };

    public bool IsValidation { get; init; }
}
