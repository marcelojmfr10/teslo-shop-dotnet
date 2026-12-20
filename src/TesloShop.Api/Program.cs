var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => "TesloShop");
app.Run();

public partial class Program;
