using TesloShop.Api.Common.Auth;
using TesloShop.Api.Common.Endpoints;
using TesloShop.Api.Features.Auth;

namespace TesloShop.Api.Features.Products;

public sealed class ProductsEndpoints : IEndpoint
{
    public void Map(RouteGroupBuilder api)
    {
        var g = api.MapGroup("/products");
        g.MapPost("", CreateProduct.Handle).RequireAuth();
        g.MapGet("", FindProducts.Handle);
        g.MapGet("/{term}", FindProduct.Handle);
        g.MapPatch("/{id}", UpdateProduct.Handle).RequireAuth(Roles.Admin);
        g.MapDelete("/{id}", DeleteProduct.Handle).RequireAuth(Roles.Admin);
    }
}

static class ProductShape
{
    public static readonly string[] Genders = ["men", "women", "kid", "unisex"];

    public static string NormalizeSlug(string slug) =>
        slug.ToLowerInvariant().Replace(" ", "_").Replace("'", "");

    /// <summary>Forma pública del producto: images como lista de urls, sin userId ni password.</summary>
    public static Dictionary<string, object?> Body(Product p, bool withUser) 
    {
        var body = new Dictionary<string, object?>
        {
            ["id"] = p.Id,
            ["title"] = p.Title,
            ["price"] = p.Price,
            ["description"] = p.Description,
            ["slug"] = p.Slug,
            ["stock"] = p.Stock,
            ["sizes"] = p.Sizes,
            ["gender"] = p.Gender,
            ["tags"] = p.Tags,
            ["images"] = p.Images.OrderBy(i => i.Id).Select(i => i.Url).ToList(),
        };
        if (withUser) body["user"] = p.User is null ? null : AuthEndpoints.UserBody(p.User);
        return body;
    }

    public static Dictionary<string, object?> UniqueData(string? title, string slug) =>
        new() { ["title"] = title, ["slug"] = slug };
}
