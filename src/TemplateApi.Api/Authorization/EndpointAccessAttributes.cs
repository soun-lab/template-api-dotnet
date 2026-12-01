namespace TemplateApi.Api.Authorization;

/// <summary>
/// Regra de acesso de um endpoint, lida pelo <see cref="Middleware.FirebaseAuthMiddleware"/>.
/// Toda action precisa de uma (na própria action ou no controller); sem ela a API nega o acesso (403).
/// Quando os dois declaram, vale a da action.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = true, AllowMultiple = false)]
public abstract class EndpointAccessAttribute : Attribute;

/// <summary>Sem token. Só para leitura (GET); os testes de arquitetura barram escrita pública.</summary>
public sealed class PublicEndpointAttribute : EndpointAccessAttribute;

/// <summary>Qualquer conta com token válido do Firebase.</summary>
public sealed class AuthenticatedOnlyAttribute : EndpointAccessAttribute;

/// <summary>Só contas com a claim <c>admin</c> (dada pelo <c>--grant-admin</c>).</summary>
public sealed class AdminOnlyAttribute : EndpointAccessAttribute;
