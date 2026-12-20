using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using TesloShop.Api.Common.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TesloShop.Api.Tests;

public sealed class TesloFactory : WebApplicationFactory<Program>
{
    public const string Secret = "test-secret-teslo-shop-0123456789-abcdef";

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default",
            "Server=(localdb)\\MSSQLLocalDB;Database=TesloDB_Test;Trusted_Connection=True;TrustServerCertificate=True");
        builder.UseSetting("Jwt:Secret", Secret);
        builder.UseSetting("HostApi", "http://localhost:3000/api");
    }

    static readonly Lock Gate = new();
    static bool _migrated;

    public async Task<T> WithDb<T>(Func<TesloDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TesloDbContext>();
        lock (Gate) { if (!_migrated) { db.Database.Migrate(); _migrated = true; } }
        return await action(db);
    }

    public Task WithDb(Func<TesloDbContext, Task> action) => WithDb<int>(async db => { await action(db); return 0; });

    /// <summary>Registra un usuario con email único y devuelve (email, token, id).</summary>
    public async Task<(string Email, string Token, Guid Id)> RegisterUser(HttpClient c, string[]? roles = null)
    {
        await WithDb(_ => Task.CompletedTask); // asegura migración
        var email = $"t{Guid.NewGuid():N}@test.com";
        var res = await c.PostAsJsonAsync("/api/auth/register", new { email, password = "Abc12345", fullName = "Tester" });
        var body = JsonNode.Parse(await res.Content.ReadAsStringAsync())!;
        var id = Guid.Parse((string)body["user"]!["id"]!);
        if (roles is not null)
            await WithDb(async db => await db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.Roles, roles.ToList())));
        return (email, (string)body["token"]!, id);
    }

    public Task DeleteUser(string email) =>
        WithDb(async db => await db.Users.Where(u => u.Email == email).ExecuteDeleteAsync());
}

public static class HttpExtensions
{
    public static async Task<JsonNode> Json(this HttpResponseMessage r) =>
        JsonNode.Parse(await r.Content.ReadAsStringAsync())!;

    public static HttpClient Bearer(this HttpClient c, string token)
    {
        c.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return c;
    }
}
