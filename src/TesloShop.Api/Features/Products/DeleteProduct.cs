using TesloShop.Api.Common.Validation;

namespace TesloShop.Api.Features.Products;

static class DeleteProduct
{
    public static async Task<IResult> Handle(string id, TesloDbContext db)
    {
        var guid = Guards.ParseUuid(id);
        await FindProduct.Find(db, id); // 404 si no existe
        await db.Products.Where(p => p.Id == guid).ExecuteDeleteAsync();
        return Results.Ok();
    }
}
