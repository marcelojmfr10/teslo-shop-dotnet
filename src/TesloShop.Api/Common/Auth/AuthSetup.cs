using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Common.Auth;

public sealed class AuthFailure(string message) : Exception(message);

public sealed class TokenService(IConfiguration config)
{
    SymmetricSecurityKey Key => new(Encoding.UTF8.GetBytes(Secret(config)));

    public static string Secret(IConfiguration config) =>
        config["Jwt:Secret"] is { Length: >= 32 } s ? s : throw new InvalidOperationException("Jwt:Secret (mín. 32 caracteres) no configurado");

    /// <summary>Token HS256 con payload {id}, válido 2 horas.</summary>
    public string Create(Guid userId) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Claims = new Dictionary<string, object> { ["id"] = userId.ToString() },
        Expires = DateTime.UtcNow.AddHours(2),
        SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256),
    });

    public Guid? ValidateAndGetId(string token)
    {
        var r = new JsonWebTokenHandler().ValidateTokenAsync(token, ValidationParameters(config)).GetAwaiter().GetResult();
        return r.IsValid && Guid.TryParse(r.Claims["id"]?.ToString(), out var id) ? id : null;
    }

    public static TokenValidationParameters ValidationParameters(IConfiguration config) => new()
    {
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret(config))),
        ValidateIssuer = false,
        ValidateAudience = false,
        ClockSkew = TimeSpan.Zero,
    };
}

public static class AuthSetup
{
    public const string UserKey = "teslo.user";

    public static User GetUser(this HttpContext ctx) =>
        ctx.Items[UserKey] as User ?? throw HttpError.Internal("User not found (request)");

    public static IServiceCollection AddTesloAuth(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<TokenService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = TokenService.ValidationParameters(config);
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async ctx =>
                {
                    var db = ctx.HttpContext.RequestServices.GetRequiredService<TesloDbContext>();
                    var ok = Guid.TryParse(ctx.Principal?.FindFirstValue("id"), out var id);
                    var user = ok ? await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id) : null;

                    if (user is null) ctx.Fail(new AuthFailure("Token not valid"));
                    else if (!user.IsActive) ctx.Fail(new AuthFailure("User is inactive, talk with an admin"));
                    else ctx.HttpContext.Items[UserKey] = user;
                },
                OnChallenge = async ctx =>
                {
                    ctx.HandleResponse();
                    ctx.Response.StatusCode = 401;
                    // sin token / token inválido: {"message":"Unauthorized","statusCode":401} (passport-jwt)
                    object body = ctx.AuthenticateFailure is AuthFailure f
                        ? new Dictionary<string, object?> { ["message"] = f.Message, ["error"] = "Unauthorized", ["statusCode"] = 401 }
                        : new Dictionary<string, object?> { ["message"] = "Unauthorized", ["statusCode"] = 401 };
                    await ctx.Response.WriteAsJsonAsync(body);
                },
            };
        });
        services.AddAuthorization();
        return services;
    }

    /// <summary>@Auth(...roles) de Nest: token válido y, si se piden roles, al menos uno.</summary>
    public static TBuilder RequireAuth<TBuilder>(this TBuilder builder, params string[] roles)
        where TBuilder : IEndpointConventionBuilder
    {
        builder.RequireAuthorization();
        if (roles.Length > 0)
            builder.AddEndpointFilter(async (ctx, next) =>
            {
                var user = ctx.HttpContext.GetUser();
                if (!user.Roles.Any(roles.Contains))
                    throw HttpError.Forbidden($"User {user.FullName} need a valid role: [{string.Join(",", roles)}]");
                return await next(ctx);
            });
        return builder;
    }
}

public static class Roles
{
    public const string Admin = "admin";
    public const string SuperUser = "super-user";
    public const string User = "user";
}
