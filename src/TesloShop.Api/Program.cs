using Scalar.AspNetCore;
using TesloShop.Api.Common.Auth;
using TesloShop.Api.Common.Endpoints;
using TesloShop.Api.Common.Errors;
using TesloShop.Api.Features.Messages;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TesloDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddTesloAuth(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddSignalR();
builder.Services.AddSingleton<ConnectedClients>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseHttpErrors();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGroup("/api").MapEndpoints();
app.MapHub<MessagesHub>(MessagesHub.Route);
app.MapNotFound();

app.Run();

public partial class Program;
