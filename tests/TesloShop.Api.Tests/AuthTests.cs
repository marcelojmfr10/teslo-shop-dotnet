using Microsoft.EntityFrameworkCore;
using TesloShop.Api.Common.Data;
using System.Net;
using System.Net.Http.Json;

namespace TesloShop.Api.Tests;

[TestClass]
public class AuthTests
{
    static readonly TesloFactory F = new();

    [TestMethod]
    public async Task Register_NoBody_ListsAllValidationMessages()
    {
        var res = await F.CreateClient().PostAsync("/api/auth/register", null);
        Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
        var msgs = ((await res.Json())["message"]!.AsArray()).Select(x => (string)x!).ToList();
        foreach (var m in new[]
        {
            "email must be an email", "email must be a string",
            "The password must have a uppercase, lowercase letter and a number",
            "password must be shorter than or equal to 50 characters",
            "password must be longer than or equal to 6 characters", "password must be a string",
            "fullName must be longer than or equal to 1 characters", "fullName must be a string",
        })
            CollectionAssert.Contains(msgs, m);
    }

    [TestMethod]
    public async Task Register_ExtraProperty_IsRejected()
    {
        var res = await F.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = "a@b.com", password = "Abc12345", fullName = "x", isAdmin = true });
        Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
        StringAssert.Contains((await res.Json()).ToString(), "property isAdmin should not exist");
    }

    [TestMethod]
    public async Task Register_SameEmail_Fails_AndPasswordIsNeverReturned()
    {
        var c = F.CreateClient();
        var (email, _, _) = await F.RegisterUser(c);
        try
        {
            var res = await c.PostAsJsonAsync("/api/auth/register", new { email, password = "Abc12345", fullName = "x" });
            Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.AreEqual($"Key (email)=({email}) already exists.", (string)(await res.Json())["message"]!);

            var login = await c.PostAsJsonAsync("/api/auth/login", new { email, password = "Abc12345" });
            Assert.AreEqual(HttpStatusCode.Created, login.StatusCode);
            var body = await login.Json();
            Assert.IsNull(body["user"]!["password"]);
            Assert.IsNotNull(body["token"]);
        }
        finally { await F.DeleteUser(email); }
    }

    [TestMethod]
    public async Task Login_WrongCredentials_Return401()
    {
        var c = F.CreateClient();
        var (email, _, _) = await F.RegisterUser(c);
        try
        {
            var bad = await c.PostAsJsonAsync("/api/auth/login", new { email, password = "Wrong1234" });
            Assert.AreEqual(HttpStatusCode.Unauthorized, bad.StatusCode);
            Assert.AreEqual("Credentials are not valid (password)", (string)(await bad.Json())["message"]!);

            var none = await c.PostAsJsonAsync("/api/auth/login", new { email = "nadie@x.com", password = "Abc12345" });
            Assert.AreEqual("Credentials are not valid (email)", (string)(await none.Json())["message"]!);
        }
        finally { await F.DeleteUser(email); }
    }

    [TestMethod]
    public async Task Private_NoToken_401_WithToken_200()
    {
        var c = F.CreateClient();
        var res = await c.GetAsync("/api/auth/private");
        Assert.AreEqual(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.AreEqual("Unauthorized", (string)(await res.Json())["message"]!);

        var (email, token, _) = await F.RegisterUser(c);
        try
        {
            var ok = await c.Bearer(token).GetAsync("/api/auth/private");
            Assert.AreEqual(HttpStatusCode.OK, ok.StatusCode);
            Assert.AreEqual(email, (string)(await ok.Json())["userEmail"]!);

            var status = await c.GetAsync("/api/auth/check-status");
            Assert.IsNotNull((await status.Json())["token"]);
        }
        finally { await F.DeleteUser(email); }
    }

    [TestMethod]
    public async Task Roles_Forbidden_Then_Allowed()
    {
        var c = F.CreateClient();
        var (email, token, id) = await F.RegisterUser(c);
        try
        {
            var denied = await c.Bearer(token).GetAsync("/api/auth/private3");
            Assert.AreEqual(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.AreEqual("User Tester need a valid role: [admin,super-user]", (string)(await denied.Json())["message"]!);

            await F.WithDb(async db => await db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.Roles, new List<string> { "admin" })));
            Assert.AreEqual(HttpStatusCode.OK, (await c.GetAsync("/api/auth/private3")).StatusCode);
            Assert.AreEqual(HttpStatusCode.OK, (await c.GetAsync("/api/auth/private2")).StatusCode);
        }
        finally { await F.DeleteUser(email); }
    }

    [TestMethod]
    public async Task InactiveUser_TokenRejected()
    {
        var c = F.CreateClient();
        var (email, token, id) = await F.RegisterUser(c);
        try
        {
            await F.WithDb(async db => await db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));
            var res = await c.Bearer(token).GetAsync("/api/auth/check-status");
            Assert.AreEqual(HttpStatusCode.Unauthorized, res.StatusCode);
            Assert.AreEqual("User is inactive, talk with an admin", (string)(await res.Json())["message"]!);
        }
        finally { await F.DeleteUser(email); }
    }
}
