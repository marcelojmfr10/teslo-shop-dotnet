using System.Net;
using System.Net.Http.Headers;

namespace TesloShop.Api.Tests;

[TestClass]
public class FilesTests
{
    static readonly TesloFactory F = new();

    static MultipartFormDataContent Form(string contentType, string name = "file")
    {
        var bytes = new ByteArrayContent([0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3]);
        bytes.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { bytes, name, "x.bin" } };
    }

    [TestMethod]
    public async Task Upload_Image_ThenDownload()
    {
        var c = F.CreateClient();
        var res = await c.PostAsync("/api/files/product", Form("image/jpeg"));
        Assert.AreEqual(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Json();
        var name = (string)body["fileName"]!;
        try
        {
            StringAssert.EndsWith(name, ".jpeg");
            Assert.AreEqual($"http://localhost:3000/api/files/product/{name}", (string)body["secureUrl"]!);

            var get = await c.GetAsync($"/api/files/product/{name}");
            Assert.AreEqual(HttpStatusCode.OK, get.StatusCode);
            Assert.AreEqual("image/jpeg", get.Content.Headers.ContentType!.MediaType);
        }
        finally
        {
            File.Delete(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "TesloShop.Api", "static", "products", name));
        }
    }

    [TestMethod]
    public async Task Upload_NotImage_400()
    {
        var c = F.CreateClient();
        var res = await c.PostAsync("/api/files/product", Form("text/plain"));
        Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.AreEqual("Make sure that the file is an image", (string)(await res.Json())["message"]!);
        Assert.AreEqual(HttpStatusCode.BadRequest, (await c.PostAsync("/api/files/product", null)).StatusCode);
    }

    [TestMethod]
    public async Task Get_Missing_400()
    {
        var res = await F.CreateClient().GetAsync("/api/files/product/nada.jpg");
        Assert.AreEqual(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.AreEqual("No product found with image nada.jpg", (string)(await res.Json())["message"]!);
    }
}
