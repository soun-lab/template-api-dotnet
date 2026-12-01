using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using TemplateApi.Api.Authorization;

namespace TemplateApi.Api.Tests.Architecture;

/// <summary>
/// Regras de acesso verificadas por reflection sobre os controllers. Cada regra devolve as violações
/// em texto, para o teste mostrar exatamente qual action quebrou.
/// </summary>
internal static class EndpointAccessRules
{
    /// <summary>
    /// Actions públicas que podem escrever (ex.: login, refresh). Vazio no template: toda escrita exige token.
    /// Formato: <c>NomeDoController.Action</c>.
    /// </summary>
    public static readonly HashSet<string> AllowedPublicWrites = [];

    public static IReadOnlyList<Type> ControllersOf(Assembly assembly) =>
        assembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && t is { IsAbstract: false, IsPublic: true })
            .ToList();

    public static IEnumerable<MethodInfo> ActionsOf(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() == null);

    /// <summary>O atributo que vale: o da action, senão o do controller (mesma regra do middleware).</summary>
    public static EndpointAccessAttribute? AccessOf(MethodInfo action) =>
        action.GetCustomAttribute<EndpointAccessAttribute>()
        ?? action.DeclaringType!.GetCustomAttribute<EndpointAccessAttribute>(inherit: true);

    private static IEnumerable<string> HttpMethodsOf(MethodInfo action) =>
        action.GetCustomAttributes<HttpMethodAttribute>().SelectMany(a => a.HttpMethods);

    private static string Name(MethodInfo action) => $"{action.DeclaringType!.Name}.{action.Name}";

    public static IEnumerable<string> MissingAccessAttribute(IEnumerable<Type> controllers) =>
        from c in controllers
        from a in ActionsOf(c)
        where AccessOf(a) == null
        select $"{Name(a)} não declara [PublicEndpoint], [AuthenticatedOnly] nem [AdminOnly].";

    public static IEnumerable<string> PublicWrite(IEnumerable<Type> controllers) =>
        from c in controllers
        from a in ActionsOf(c)
        where AccessOf(a) is PublicEndpointAttribute
              && HttpMethodsOf(a).Any(m => m is not ("GET" or "HEAD"))
              && !AllowedPublicWrites.Contains(Name(a))
        select $"{Name(a)} é [PublicEndpoint] mas aceita escrita.";

    public static IEnumerable<string> All(IReadOnlyList<Type> controllers) =>
        MissingAccessAttribute(controllers).Concat(PublicWrite(controllers));
}
