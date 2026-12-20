using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using System.Text.Json;

namespace TesloShop.Api.Tests;

[TestClass]
public class MessagesHubTests
{
    static readonly TesloFactory F = new();

    static HubConnection Connect(string? token) => new HubConnectionBuilder()
        .WithUrl("http://localhost/hubs/messages", o =>
        {
            o.HttpMessageHandlerFactory = _ => F.Server.CreateHandler();
            o.Transports = HttpTransportType.LongPolling;
            if (token is not null) o.Headers["authentication"] = token;
        }).Build();

    [TestMethod]
    public async Task Connect_Broadcast_AndInvalidTokenRejected()
    {
        var c = F.CreateClient();
        var (email, token, _) = await F.RegisterUser(c);
        await using var hub = Connect(token);
        var updated = new TaskCompletionSource<string[]>();
        var message = new TaskCompletionSource<JsonElement>();
        hub.On<string[]>("clientes-updated", ids => updated.TrySetResult(ids));
        hub.On<JsonElement>("message-from-server", m => message.TrySetResult(m));
        try
        {
            await hub.StartAsync();
            Assert.AreEqual(1, (await updated.Task.WaitAsync(TimeSpan.FromSeconds(5))).Length);

            await hub.InvokeAsync("message-from-client", new { message = "hola" });
            var m = await message.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual("hola", m.GetProperty("message").GetString());
            Assert.AreEqual("Tester", m.GetProperty("fullName").GetString());

            // token inválido: el servidor cierra la conexión
            await using var bad = Connect("token-falso");
            var closed = new TaskCompletionSource();
            bad.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
            try { await bad.StartAsync(); } catch { closed.TrySetResult(); }
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            await hub.StopAsync();
            await F.DeleteUser(email);
        }
    }
}
