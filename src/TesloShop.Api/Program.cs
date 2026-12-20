var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TesloDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();
app.MapGet("/", () => "TesloShop");
app.Run();

public partial class Program;
