using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using TesloShop.Api.Common.Auth;

namespace TesloShop.Api.Features.Messages;

/// <summary>Equivalente del gateway Socket.IO: un cliente por usuario, token en header `authentication` o `access_token`.</summary>
public sealed class ConnectedClients
{
    readonly ConcurrentDictionary<string, (HubCallerContext Context, User User)> _clients = new();

    public void Add(HubCallerContext ctx, User user)
    {
        // un usuario = una conexión: se expulsa la anterior
        foreach (var (id, c) in _clients.Where(x => x.Value.User.Id == user.Id).ToList())
        {
            _clients.TryRemove(id, out _);
            c.Context.Abort();
        }
        _clients[ctx.ConnectionId] = (ctx, user);
    }

    public bool Remove(string connectionId) => _clients.TryRemove(connectionId, out _);
    public string[] Ids() => [.. _clients.Keys];
    public string FullName(string connectionId) => _clients.TryGetValue(connectionId, out var c) ? c.User.FullName : "";
}

public sealed class MessagesHub(ConnectedClients clients, TokenService tokens, TesloDbContext db) : Hub
{
    public const string Route = "/hubs/messages";

    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext()!;
        var token = http.Request.Headers["authentication"].FirstOrDefault() ?? http.Request.Query["access_token"].FirstOrDefault();

        var id = token is null ? null : tokens.ValidateAndGetId(token);
        var user = id is null ? null : await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id && u.IsActive);
        if (user is null)
        {
            Context.Abort();
            return;
        }

        clients.Add(Context, user);
        await Clients.All.SendAsync("clientes-updated", clients.Ids());
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (clients.Remove(Context.ConnectionId))
            await Clients.All.SendAsync("clientes-updated", clients.Ids());
    }

    public record NewMessage(string? Message);

    [HubMethodName("message-from-client")]
    public Task MessageFromClient(NewMessage payload) =>
        Clients.All.SendAsync("message-from-server", new
        {
            fullName = clients.FullName(Context.ConnectionId),
            message = string.IsNullOrEmpty(payload.Message) ? "no message" : payload.Message,
        });
}
