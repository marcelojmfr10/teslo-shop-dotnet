using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace TesloShop.Api.Tests;

[TestClass]
public class ProductsTests
{
    static readonly TesloFactory F = new();

    static object NewProduct(string title, string[]? images = null) => new
    {
        title, price = 50, sizes = new[] { "M", "L" }, gender = "men", tags = new[] { "t" }, images = images ?? ["a.jpg", "b.jpg"],
    };

    [TestMethod]
    public async Task Create_RequiresToken() =>
        Assert.AreEqual(HttpStatusCode.Unauthorized, (await F.CreateClient().PostAsJsonAsync("/api/products", NewProduct("x"))).StatusCode);

    [TestMethod]
    public async Task Create_Validates()
    {
        var c = F.CreateClient();
        var (email, token, _) = await F.RegisterUser(c);
        try
        {
            var res = await c.Bearer(token).PostAsJsonAsync("/api/products", new { price = -1, gender = "x" });
            Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
            var text = (await res.Json()).ToString();
            StringAssert.Contains(text, "title must be a string");
            StringAssert.Contains(text, "price must be a positive number");
            StringAssert.Contains(text, "sizes must be an array");
            StringAssert.Contains(text, "gender must be one of the following values: men, women, kid, unisex");
        }
        finally { await F.DeleteUser(email); }
    }

    [TestMethod]
    public async Task Crud_Flow()
    {
        var c = F.CreateClient();
        var (email, token, id) = await F.RegisterUser(c, ["admin"]);
        var title = $"Camisa Teslo's {Guid.NewGuid():N}";
        try
        {
            c.Bearer(token);
            var create = await c.PostAsJsonAsync("/api/products", NewProduct(title));
            Assert.AreEqual(HttpStatusCode.Created, create.StatusCode);
            var created = await create.Json();
            var pid = (string)created["id"]!;
            Assert.AreEqual(title.ToLowerInvariant().Replace(" ", "_").Replace("'", ""), (string)created["slug"]!);
            Assert.AreEqual(2, created["images"]!.AsArray().Count);
            Assert.IsNull(created["userId"]);
            Assert.IsNull(created["user"]!["password"]);

            // título duplicado
            var dup = await c.PostAsJsonAsync("/api/products", NewProduct(title));
            Assert.AreEqual(HttpStatusCode.BadRequest, dup.StatusCode);
            StringAssert.StartsWith((string)(await dup.Json())["message"]!, "Key (");

            // búsqueda por id, slug y título
            var byId = await c.GetAsync($"/api/products/{pid}");
            Assert.AreEqual("a.jpg", (string)(await byId.Json())["images"]![0]!);
            Assert.AreEqual(HttpStatusCode.OK, (await c.GetAsync($"/api/products/{(string)created["slug"]!}")).StatusCode);
            Assert.AreEqual(HttpStatusCode.OK, (await c.GetAsync($"/api/products/{Uri.EscapeDataString(title.ToUpperInvariant())}")).StatusCode);
            Assert.AreEqual(HttpStatusCode.NotFound, (await c.GetAsync("/api/products/no-existe")).StatusCode);

            // listado con filtros
            var list = await c.GetAsync($"/api/products?q={Uri.EscapeDataString(title)}&sizes=m,l&gender=men&minPrice=10&maxPrice=60&limit=5&offset=0");
            var listBody = await list.Json();
            Assert.AreEqual(1, (int)listBody["count"]!);
            Assert.AreEqual(1, (int)listBody["pages"]!);
            Assert.AreEqual(pid, (string)listBody["products"]![0]!["id"]!);
            Assert.AreEqual(0, (await (await c.GetAsync($"/api/products?q={Uri.EscapeDataString(title)}&sizes=XXL")).Json())["products"]!.AsArray().Count);

            // update reemplaza imágenes
            var patch = await c.PatchAsJsonAsync($"/api/products/{pid}", new { price = 99, images = new[] { "z.jpg" } });
            Assert.AreEqual(HttpStatusCode.OK, patch.StatusCode);
            var updated = await patch.Json();
            Assert.AreEqual(99, (double)updated["price"]!);
            Assert.AreEqual(1, updated["images"]!.AsArray().Count);

            // validaciones de ruta/query
            Assert.AreEqual(HttpStatusCode.BadRequest, (await c.PatchAsJsonAsync("/api/products/xyz", new { price = 1 })).StatusCode);
            Assert.AreEqual(HttpStatusCode.NotFound, (await c.PatchAsJsonAsync($"/api/products/{Guid.NewGuid()}", new { price = 1 })).StatusCode);
            var badQuery = await c.GetAsync("/api/products?limit=0&foo=1");
            Assert.AreEqual(HttpStatusCode.BadRequest, badQuery.StatusCode);
            StringAssert.Contains((await badQuery.Json()).ToString(), "limit must be a positive number");

            Assert.AreEqual(HttpStatusCode.OK, (await c.DeleteAsync($"/api/products/{pid}")).StatusCode);
            Assert.AreEqual(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/products/{pid}")).StatusCode);
            Assert.AreEqual(0, await F.WithDb(db => db.ProductImages.CountAsync(i => i.Url == "z.jpg" || i.Url == "a.jpg" && i.ProductId == Guid.Parse(pid))));
        }
        finally
        {
            await F.WithDb(async db => await db.Products.Where(p => p.Title == title).ExecuteDeleteAsync());
            await F.DeleteUser(email);
        }
    }

    [TestMethod]
    public async Task UpdateAndDelete_RequireAdmin()
    {
        var c = F.CreateClient();
        var (email, token, _) = await F.RegisterUser(c);
        try
        {
            c.Bearer(token);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await c.PatchAsJsonAsync($"/api/products/{Guid.NewGuid()}", new { price = 1 })).StatusCode);
            Assert.AreEqual(HttpStatusCode.Forbidden, (await c.DeleteAsync($"/api/products/{Guid.NewGuid()}")).StatusCode);
        }
        finally { await F.DeleteUser(email); }
    }
}
