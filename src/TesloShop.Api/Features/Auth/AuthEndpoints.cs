using System.Text.RegularExpressions;
using TesloShop.Api.Common.Auth;
using TesloShop.Api.Common.Endpoints;
using TesloShop.Api.Common.Errors;
using TesloShop.Api.Common.Validation;

namespace TesloShop.Api.Features.Auth;

public sealed class AuthEndpoints : IEndpoint
{
    public void Map(RouteGroupBuilder api)
    {
        var g = api.MapGroup("/auth");
        g.MapPost("/register", Register.Handle);
        g.MapPost("/login", Login.Handle);
        g.MapGet("/check-status", CheckStatus.Handle).RequireAuth();
        g.MapGet("/private", Private.Handle).RequireAuth();
        g.MapGet("/private2", Private.Handle2).RequireAuth(Roles.SuperUser, Roles.Admin);
        g.MapGet("/private3", Private.Handle3).RequireAuth(Roles.Admin, Roles.SuperUser);
    }

    // Misma expresión que class-validator en CreateUserDto / LoginUserDto
    internal static readonly Regex PasswordRule =
        new(@"(?:(?=.*\d)|(?=.*\W+))(?![.\n])(?=.*[A-Z])(?=.*[a-z]).*$", RegexOptions.Compiled);
    internal const string PasswordMessage = "The password must have a uppercase, lowercase letter and a number";

    /// <summary>Nunca expone el hash de la contraseña.</summary>
    internal static object UserBody(User u) => new { u.Id, u.Email, u.FullName, u.IsActive, u.Roles };
}

static class Register
{
    public static async Task<IResult> Handle(HttpRequest req, TesloDbContext db, TokenService tokens)
    {
        var r = new DtoReader(await DtoReader.ReadBodyAsync(req), "email", "password", "fullName");
        var email = r.String("email", email: true);
        var password = r.String("password", min: 6, max: 50, matches: AuthEndpoints.PasswordRule, matchesMessage: AuthEndpoints.PasswordMessage);
        var fullName = r.String("fullName", min: 1);
        r.ThrowIfInvalid();

        email = email!.ToLowerInvariant().Trim();
        var user = new User { Email = email, FullName = fullName!, Password = BCrypt.Net.BCrypt.HashPassword(password, 10) };
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (UniqueViolation.Message(e, new Dictionary<string, object?> { ["email"] = email }) is { } msg)
        {
            throw HttpError.BadRequest(msg);
        }

        return Results.Json(new { user = AuthEndpoints.UserBody(user), token = tokens.Create(user.Id) }, statusCode: 201);
    }
}

static class Login
{
    public static async Task<IResult> Handle(HttpRequest req, TesloDbContext db, TokenService tokens)
    {
        var r = new DtoReader(await DtoReader.ReadBodyAsync(req), "email", "password");
        var email = r.String("email", email: true);
        var password = r.String("password", min: 6, max: 50, matches: AuthEndpoints.PasswordRule, matchesMessage: AuthEndpoints.PasswordMessage);
        r.ThrowIfInvalid();

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email && u.IsActive)
            ?? throw HttpError.Unauthorized("Credentials are not valid (email)");

        if (!BCrypt.Net.BCrypt.Verify(password, user.Password))
            throw HttpError.Unauthorized("Credentials are not valid (password)");

        return Results.Json(new { user = AuthEndpoints.UserBody(user), token = tokens.Create(user.Id) }, statusCode: 201);
    }
}

static class CheckStatus
{
    public static IResult Handle(HttpContext ctx, TokenService tokens)
    {
        var user = ctx.GetUser();
        return Results.Ok(new { user = AuthEndpoints.UserBody(user), token = tokens.Create(user.Id) });
    }
}

static class Private
{
    public static IResult Handle(HttpContext ctx)
    {
        var user = ctx.GetUser();
        return Results.Ok(new
        {
            ok = true,
            message = "hola mundo private",
            user = AuthEndpoints.UserBody(user),
            userEmail = user.Email,
            rawHeaders = ctx.Request.Headers.SelectMany(h => new[] { h.Key, h.Value.ToString() }).ToArray(),
            headers = ctx.Request.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => h.Value.ToString()),
        });
    }

    public static IResult Handle2(HttpContext ctx) => Results.Ok(new { ok = true, user = AuthEndpoints.UserBody(ctx.GetUser()) });
    public static IResult Handle3(HttpContext ctx) => Results.Ok(new { ok = true, user = AuthEndpoints.UserBody(ctx.GetUser()) });
}
