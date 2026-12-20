using System.Reflection;

namespace TesloShop.Api.Common.Endpoints;

/// <summary>Cada feature registra sus rutas; se descubren por reflexión.</summary>
public interface IEndpoint
{
    void Map(RouteGroupBuilder api);
}

public static class EndpointExtensions
{
    public static void MapEndpoints(this RouteGroupBuilder api)
    {
        var types = Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false } && t.IsAssignableTo(typeof(IEndpoint)));
        foreach (var t in types) ((IEndpoint)Activator.CreateInstance(t)!).Map(api);
    }
}
