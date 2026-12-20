using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Common.Validation;

public static class Guards
{
    /// <summary>ParseUUIDPipe de Nest.</summary>
    public static Guid ParseUuid(string value) =>
        Guid.TryParseExact(value, "D", out var id)
            ? id
            : throw HttpError.BadRequest("Validation failed (uuid is expected)");
}
