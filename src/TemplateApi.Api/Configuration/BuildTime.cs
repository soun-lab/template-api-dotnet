using System.Reflection;

namespace TemplateApi.Api.Configuration;

public static class BuildTime
{
    /// <summary>
    /// O build roda o <c>Program.cs</c> pelo GetDocument.Insider para gerar o <c>openapi.json</c>.
    /// Nesse modo não há credencial do Firebase, e só a descrição das rotas importa.
    /// </summary>
    public static bool IsGeneratingOpenApi =>
        Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
