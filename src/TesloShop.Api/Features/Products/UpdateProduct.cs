using TesloShop.Api.Common.Auth;
using TesloShop.Api.Common.Errors;
using TesloShop.Api.Common.Validation;

namespace TesloShop.Api.Features.Products;

static class UpdateProduct
{
    public static async Task<IResult> Handle(string id, HttpContext ctx, TesloDbContext db)
    {
        var guid = Guards.ParseUuid(id);
        var r = new DtoReader(await DtoReader.ReadBodyAsync(ctx.Request), CreateProduct.Fields);
        var title = r.String("title", optional: true, min: 1);
        var price = r.Number("price", positive: true);
        var description = r.String("description", optional: true);
        var slug = r.String("slug", optional: true);
        var stock = r.Integer("stock", positive: true);
        var sizes = r.StringArray("sizes", optional: true);
        var tags = r.StringArray("tags", optional: true);
        var gender = r.OneOf("gender", ProductShape.Genders, optional: true);
        var images = r.StringArray("images", optional: true);
        r.ThrowIfInvalid();

        var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == guid)
            ?? throw HttpError.NotFound($"Product with id {id} not found");

        product.Slug = ProductShape.NormalizeSlug(slug ?? product.Slug);
        if (title is not null) product.Title = title;
        if (price is not null) product.Price = price.Value;
        if (description is not null) product.Description = description;
        if (stock is not null) product.Stock = stock.Value;
        if (sizes is not null) product.Sizes = sizes;
        if (tags is not null) product.Tags = tags;
        if (gender is not null) product.Gender = gender;
        product.UserId = ctx.GetUser().Id;

        if (images is not null)
        {
            db.ProductImages.RemoveRange(product.Images);
            product.Images = images.Select(url => new ProductImage { Url = url }).ToList();
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (UniqueViolation.Message(e, ProductShape.UniqueData(title, product.Slug)) is { } msg)
        {
            throw HttpError.BadRequest(msg);
        }

        var (updated, withUser) = await FindProduct.Find(db, id);
        return Results.Ok(ProductShape.Body(updated, withUser));
    }
}
