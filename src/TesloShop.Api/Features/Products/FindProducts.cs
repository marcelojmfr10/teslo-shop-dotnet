using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Features.Products;

static class FindProducts
{
    static readonly string[] Known = ["limit", "offset", "gender", "minPrice", "maxPrice", "sizes", "q"];
    static readonly string[] Genders = ["men", "women", "unisex", "kid", ""];

    public static async Task<IResult> Handle(HttpRequest req, TesloDbContext db)
    {
        var q = req.Query;
        var errors = new List<string>();

        bool TryNum(string name, out double d)
        {
            d = 0;
            return q.TryGetValue(name, out var v)
                && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)
                && double.IsFinite(d);
        }

        var limit = 10;
        if (q.ContainsKey("limit"))
        {
            if (TryNum("limit", out var l) && l > 0) limit = (int)l;
            else errors.Add("limit must be a positive number");
        }
        var offset = 0;
        if (q.ContainsKey("offset"))
        {
            if (TryNum("offset", out var o) && o >= 0) offset = (int)o;
            else errors.Add("offset must not be less than 0");
        }
        double? min = null, max = null;
        if (q.ContainsKey("minPrice")) { if (TryNum("minPrice", out var v) && v >= 0) min = v; else errors.Add("minPrice must not be less than 0"); }
        if (q.ContainsKey("maxPrice")) { if (TryNum("maxPrice", out var v) && v >= 0) max = v; else errors.Add("maxPrice must not be less than 0"); }

        var gender = q.TryGetValue("gender", out var g) ? g.ToString() : "";
        if (!Genders.Contains(gender)) errors.Add($"gender must be one of the following values: {string.Join(", ", Genders)}");

        foreach (var key in q.Keys.Where(k => !Known.Contains(k))) errors.Add($"property {key} should not exist");
        if (errors.Count > 0) throw HttpError.Validation(errors);

        var query = db.Products.AsNoTracking().AsQueryable();
        if (gender != "") query = query.Where(p => p.Gender == gender);
        if (min is not null) query = query.Where(p => p.Price >= min);
        if (max is not null) query = query.Where(p => p.Price <= max);
        if (q.TryGetValue("sizes", out var sizesRaw) && sizesRaw.ToString() != "")
            foreach (var size in sizesRaw.ToString().ToUpperInvariant().Split(','))
                query = query.Where(p => p.Sizes.Contains(size)); // hasEvery
        if (q.TryGetValue("q", out var term) && term.ToString() != "")
        {
            var text = term.ToString();
            query = query.Where(p => p.Title.Contains(text));
        }

        var total = await query.CountAsync();
        var products = await query.OrderBy(p => p.Id).Skip(offset).Take(limit)
            .Include(p => p.Images).Include(p => p.User)
            .AsSplitQuery().ToListAsync();

        return Results.Ok(new
        {
            count = total,
            pages = (int)Math.Ceiling(total / (double)limit),
            products = products.Select(p => ProductShape.Body(p, withUser: true)),
        });
    }
}
