using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace TesloShop.Api.Tests;

[TestClass]
public class SeedTests
{
    static readonly TesloFactory F = new();

    [TestMethod]
    public async Task Seed_LoadsData_AndAdminCanLogin()
    {
        var c = F.CreateClient();
        await F.WithDb(_ => Task.CompletedTask);
        var res = await c.GetAsync("/api/seed");
        Assert.AreEqual(HttpStatusCode.OK, res.StatusCode);
        Assert.AreEqual("SEED EXECUTED", (string)(await res.Json())!);

        Assert.AreEqual(52, await F.WithDb(db => db.Products.CountAsync()));
        Assert.AreEqual(2, await F.WithDb(db => db.Users.CountAsync()));

        var login = await c.PostAsJsonAsync("/api/auth/login", new { email = "test1@google.com", password = "Abc123" });
        Assert.AreEqual(HttpStatusCode.Created, login.StatusCode);
        CollectionAssert.AreEqual(new[] { "admin" }, (await login.Json())["user"]!["roles"]!.AsArray().Select(x => (string)x!).ToArray());

        var list = await (await c.GetAsync("/api/products?limit=100")).Json();
        Assert.AreEqual(52, (int)list["count"]!);

        // limpia para no dejar datos entre ejecuciones
        await F.WithDb(async db => { await db.Products.ExecuteDeleteAsync(); await db.Users.ExecuteDeleteAsync(); });
    }
}
