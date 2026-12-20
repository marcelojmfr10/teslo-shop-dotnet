using System.Text.Json.Nodes;
using TesloShop.Api.Common.Errors;
using TesloShop.Api.Common.Validation;

namespace TesloShop.Api.Tests;

[TestClass]
public class DtoReaderTests
{
    [TestMethod]
    public void MissingString_FailsEveryRule()
    {
        var r = new DtoReader(null, "email");
        r.String("email", email: true);
        CollectionAssert.AreEquivalent(new[] { "email must be an email", "email must be a string" }, r.Errors);
    }

    [TestMethod]
    public void UnknownProperty_IsForbidden()
    {
        var r = new DtoReader(JsonNode.Parse("""{"hack":1}""")!.AsObject(), "email");
        var e = Assert.ThrowsExactly<HttpError>(r.ThrowIfInvalid);
        Assert.AreEqual("property hack should not exist", e.Messages[0]);
        Assert.AreEqual(400, e.Status);
    }

    [TestMethod]
    public void Validation_BodyIsArray_OthersAreString()
    {
        Assert.IsInstanceOfType<IReadOnlyList<string>>(HttpError.Validation(["a"]).ToBody() is IDictionary<string, object?> d ? d["message"] : null);
        Assert.AreEqual("x", ((IDictionary<string, object?>)HttpError.NotFound("x").ToBody())["message"]);
    }

    [TestMethod]
    public void Uuid_Invalid_Throws() =>
        Assert.ThrowsExactly<HttpError>(() => Guards.ParseUuid("nope"));
}
