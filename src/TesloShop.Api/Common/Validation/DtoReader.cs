using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Common.Validation;

/// <summary>
/// Valida un cuerpo JSON con los mismos mensajes que class-validator y aplica
/// whitelist + forbidNonWhitelisted (propiedades desconocidas -> error).
/// </summary>
public sealed class DtoReader(JsonObject? json, params string[] known)
{
    readonly JsonObject _json = json ?? [];
    public List<string> Errors { get; } = [];

    public static async Task<JsonObject?> ReadBodyAsync(HttpRequest req)
    {
        if (req.ContentLength is 0 || !req.HasJsonContentType() && req.ContentLength is null) return null;
        try
        {
            var node = await JsonNode.ParseAsync(req.Body);
            return node as JsonObject;
        }
        catch (JsonException e)
        {
            throw HttpError.BadRequest(e.Message);
        }
    }

    JsonNode? Get(string name) => _json.TryGetPropertyValue(name, out var n) ? n : null;
    bool Present(string name) => Get(name) is not null;

    /// <summary>Lanza 400 con la lista de mensajes si hubo errores (incluye propiedades no permitidas).</summary>
    public void ThrowIfInvalid()
    {
        foreach (var (key, _) in _json)
            if (!known.Contains(key)) Errors.Add($"property {key} should not exist");
        if (Errors.Count > 0) throw HttpError.Validation(Errors);
    }

    public string? String(string name, bool optional = false, int? min = null, int? max = null,
        Regex? matches = null, string? matchesMessage = null, bool email = false)
    {
        if (optional && !Present(name)) return null;

        var value = Get(name) is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
        if (value is null)
        {
            // sin valor válido: fallan todas las reglas (como class-validator)
            if (matches is not null) Errors.Add(matchesMessage!);
            if (max is not null) Errors.Add($"{name} must be shorter than or equal to {max} characters");
            if (min is not null) Errors.Add($"{name} must be longer than or equal to {min} characters");
            if (email) Errors.Add($"{name} must be an email");
            Errors.Add($"{name} must be a string");
            return null;
        }

        if (matches is not null && !matches.IsMatch(value)) Errors.Add(matchesMessage!);
        if (max is not null && value.Length > max) Errors.Add($"{name} must be shorter than or equal to {max} characters");
        if (min is not null && value.Length < min) Errors.Add($"{name} must be longer than or equal to {min} characters");
        if (email && !EmailRegex.IsMatch(value)) Errors.Add($"{name} must be an email");
        return value;
    }

    public double? Number(string name, bool positive = false)
    {
        if (!Present(name)) return null;
        if (Get(name) is JsonValue v && v.TryGetValue<double>(out var d) && double.IsFinite(d))
        {
            if (positive && d <= 0) Errors.Add($"{name} must be a positive number");
            return d;
        }
        Errors.Add($"{name} must be a number conforming to the specified constraints");
        if (positive) Errors.Add($"{name} must be a positive number");
        return null;
    }

    public int? Integer(string name, bool positive = false)
    {
        if (!Present(name)) return null;
        if (Get(name) is JsonValue v && v.TryGetValue<double>(out var d) && d == Math.Floor(d) && Math.Abs(d) < int.MaxValue)
        {
            if (positive && d <= 0) Errors.Add($"{name} must be a positive number");
            return (int)d;
        }
        Errors.Add($"{name} must be an integer number");
        if (positive) Errors.Add($"{name} must be a positive number");
        return null;
    }

    public List<string>? StringArray(string name, bool optional)
    {
        if (!Present(name))
        {
            if (!optional)
            {
                Errors.Add($"each value in {name} must be a string");
                Errors.Add($"{name} must be an array");
            }
            return null;
        }
        if (Get(name) is not JsonArray arr)
        {
            Errors.Add($"each value in {name} must be a string");
            Errors.Add($"{name} must be an array");
            return null;
        }
        var list = new List<string>();
        foreach (var item in arr)
        {
            if (item is JsonValue v && v.TryGetValue<string>(out var s)) list.Add(s);
            else
            {
                Errors.Add($"each value in {name} must be a string");
                return null;
            }
        }
        return list;
    }

    public string? OneOf(string name, string[] allowed, bool optional)
    {
        if (optional && !Present(name)) return null;
        var value = Get(name) is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
        if (value is null || !allowed.Contains(value))
        {
            Errors.Add($"{name} must be one of the following values: {string.Join(", ", allowed)}");
            return null;
        }
        return value;
    }

    static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
}
