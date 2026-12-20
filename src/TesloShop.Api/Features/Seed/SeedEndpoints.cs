using System.Text.Json;
using TesloShop.Api.Common.Endpoints;
using TesloShop.Api.Features.Products;

namespace TesloShop.Api.Features.Seed;

public sealed class SeedEndpoints : IEndpoint
{
    public void Map(RouteGroupBuilder api) => api.MapGet("/seed", RunSeed.Handle);
}

record SeedUser(string Email, string FullName, string Password, List<string> Roles);
record SeedProduct(string Title, string Description, List<string> Images, int Stock, double Price,
    List<string> Sizes, string Slug, List<string> Tags, string Gender);
record SeedData(List<SeedUser> Users, List<SeedProduct> Products);

static class RunSeed
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<IResult> Handle(TesloDbContext db, IWebHostEnvironment env)
    {
        var data = JsonSerializer.Deserialize<SeedData>(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Features", "Seed", "seed-data.json")), Json)!;

        // productos primero (FK a users), luego usuarios
        await db.Products.ExecuteDeleteAsync();
        await db.Users.ExecuteDeleteAsync();

        var users = data.Users.Select(u => new User
        {
            Email = u.Email, FullName = u.FullName, Roles = u.Roles,
            Password = BCrypt.Net.BCrypt.HashPassword(u.Password, 10),
        }).ToList();
        db.Users.AddRange(users);
        await db.SaveChangesAsync();

        foreach (var p in data.Products)
            await CreateProduct.Save(db, new Product
            {
                Title = p.Title, Description = p.Description, Stock = p.Stock, Price = p.Price,
                Sizes = p.Sizes, Tags = p.Tags, Gender = p.Gender,
            }, p.Slug, p.Images, users[0]);

        return Results.Json("SEED EXECUTED");
    }
}
