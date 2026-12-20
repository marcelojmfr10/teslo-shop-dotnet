using TesloShop.Api.Common.Auth;
using TesloShop.Api.Common.Errors;
using TesloShop.Api.Common.Validation;

namespace TesloShop.Api.Features.Products;

static class CreateProduct
{
    public static readonly string[] Fields =
        ["title", "price", "description", "slug", "stock", "sizes", "tags", "gender", "images"];

    public static async Task<IResult> Handle(HttpContext ctx, TesloDbContext db)
    {
        var r = new DtoReader(await DtoReader.ReadBodyAsync(ctx.Request), Fields);
        var title = r.String("title", min: 1);
        var price = r.Number("price", positive: true);
        var description = r.String("description", optional: true);
        var slug = r.String("slug", optional: true);
        var stock = r.Integer("stock", positive: true);
        var sizes = r.StringArray("sizes", optional: false);
        var tags = r.StringArray("tags", optional: true);
        var gender = r.OneOf("gender", ProductShape.Genders, optional: false);
        var images = r.StringArray("images", optional: true);
        r.ThrowIfInvalid();

        var user = ctx.GetUser();
        var product = await Save(db, new Product
        {
            Title = title!, Price = price ?? 0, Description = description, Stock = stock ?? 0,
            Sizes = sizes!, Tags = tags ?? [], Gender = gender!,
        }, slug, images ?? [], user);

        var body = ProductShape.Body(product, withUser: false);
        body["user"] = Features.Auth.AuthEndpoints.UserBody(user);
        return Results.Json(body, statusCode: 201);
    }

    /// <summary>Reutilizado por el seed.</summary>
    public static async Task<Product> Save(TesloDbContext db, Product product, string? slug, List<string> images, User user)
    {
        product.Slug = ProductShape.NormalizeSlug(string.IsNullOrEmpty(slug) ? product.Title : slug);
        product.UserId = user.Id;
        product.Images = images.Select(url => new ProductImage { Url = url }).ToList();
        db.Products.Add(product);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (UniqueViolation.Message(e, ProductShape.UniqueData(product.Title, product.Slug)) is { } msg)
        {
            throw HttpError.BadRequest(msg);
        }
        return product;
    }
}
