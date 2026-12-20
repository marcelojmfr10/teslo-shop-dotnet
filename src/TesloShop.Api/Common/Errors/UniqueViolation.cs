using Microsoft.Data.SqlClient;

namespace TesloShop.Api.Common.Errors;

public static class UniqueViolation
{
    /// <summary>Mensaje estilo Postgres/Nest: "Key (campo)=(valor) already exists." o null si no es un índice único.</summary>
    public static string? Message(Exception error, IReadOnlyDictionary<string, object?> data)
    {
        for (var e = error; e is not null; e = e.InnerException!)
        {
            if (e is not SqlException { Number: 2601 or 2627 } sql) continue;

            // "... with unique index 'IX_users_Email'." -> campo "email"
            var index = System.Text.RegularExpressions.Regex.Match(sql.Message, @"index '(?:IX|AK)_[^_]+_([^']+)'");
            var field = index.Success ? index.Groups[1].Value : "";
            var name = field.Length == 0 ? field : char.ToLowerInvariant(field[0]) + field[1..];
            data.TryGetValue(name, out var value);
            return $"Key ({name})=({value}) already exists.";
        }
        return null;
    }
}
