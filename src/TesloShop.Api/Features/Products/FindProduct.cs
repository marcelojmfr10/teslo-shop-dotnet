using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Features.Products;

static class FindProduct
{
    public static async Task<IResult> Handle(string term, TesloDbContext db)
    {
        var (product, withUser) = await Find(db, term);
        return Results.Ok(ProductShape.Body(product, withUser));
    }

    /// <summary>Por uuid (con user) o por título/slug (sin user, igual que Nest).</summary>
    public static async Task<(Product Product, bool WithUser)> Find(TesloDbContext db, string term)
    {
        IQueryable<Product> q = db.Products.Include(p => p.Images);
        if (Guid.TryParseExact(term, "D", out var id))
        {
            var byId = await q.Include(p => p.User).AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            return byId is null ? throw NotFound(term) : (byId, true);
        }

        var upper = term.ToUpperInvariant();
        var lower = term.ToLowerInvariant();
        var found = await q.AsNoTracking().FirstOrDefaultAsync(p => p.Title.ToUpper() == upper || p.Slug == lower);
        return found is null ? throw NotFound(term) : (found, false);
    }

    static HttpError NotFound(string term) => HttpError.NotFound($"Product with term {term} not found");
}
