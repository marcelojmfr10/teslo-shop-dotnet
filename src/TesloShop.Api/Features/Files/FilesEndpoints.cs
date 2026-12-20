using Microsoft.AspNetCore.StaticFiles;
using TesloShop.Api.Common.Endpoints;
using TesloShop.Api.Common.Errors;

namespace TesloShop.Api.Features.Files;

public sealed class FilesEndpoints : IEndpoint
{
    static readonly string[] ValidExtensions = ["jpg", "jpeg", "png", "gif"];
    static readonly FileExtensionContentTypeProvider Mime = new();

    public void Map(RouteGroupBuilder api)
    {
        var g = api.MapGroup("/files").WithTags("Files - Get and Upload");
        g.MapGet("/product/{imageName}", GetImage);
        g.MapPost("/product", Upload).DisableAntiforgery();
    }

    static string Folder(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "static", "products");

    static IResult GetImage(string imageName, IWebHostEnvironment env)
    {
        // evita rutas como ..\..\secret
        var path = Path.Combine(Folder(env), Path.GetFileName(imageName));
        if (Path.GetFileName(imageName) != imageName || !File.Exists(path))
            throw HttpError.BadRequest($"No product found with image {imageName}");

        Mime.TryGetContentType(path, out var type);
        return Results.File(path, type ?? "application/octet-stream");
    }

    static async Task<IResult> Upload(HttpRequest req, IWebHostEnvironment env, IConfiguration config)
    {
        var file = req.HasFormContentType ? (await req.ReadFormAsync()).Files.GetFile("file") : null;
        var extension = file?.ContentType.Split('/').ElementAtOrDefault(1);

        if (file is null || extension is null || !ValidExtensions.Contains(extension))
            throw HttpError.BadRequest("Make sure that the file is an image");

        Directory.CreateDirectory(Folder(env));
        var fileName = $"{Guid.NewGuid()}.{extension}";
        await using (var stream = File.Create(Path.Combine(Folder(env), fileName)))
            await file.CopyToAsync(stream);

        var secureUrl = $"{config["HostApi"]}/files/product/{fileName}";
        return Results.Json(new { secureUrl, fileName }, statusCode: 201);
    }
}
