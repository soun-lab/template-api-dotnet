using System.Text.Json;
using Microsoft.AspNetCore.ResponseCompression;
using TemplateApi.Api.Authorization;
using TemplateApi.Api.Configuration;
using TemplateApi.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddFirebase(builder.Configuration);
builder.Services.AddAuth();
builder.Services.AddItems();

builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });

builder.Services.AddApiErrors();
builder.Services.AddApiDocument();
builder.Services.AddCorsFromConfig(builder.Configuration);
builder.Services.AddHealth();

// A porta vai antes do Build: o gerador do openapi.json troca o servidor por um falso,
// que não aceita mudar a URL no app.Run(url).
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

if (args.Contains(SeedCommand.Argument))
{
    await SeedCommand.RunAsync(app.Services, app.Environment, app.Logger);
    return;
}

if (GrantAdminCommand.ParseEmail(args) is { } adminEmail)
{
    await GrantAdminCommand.RunAsync(adminEmail, app.Logger);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithMetadata(new PublicEndpointAttribute());
}

// Barreira de DEV e HOM; em PROD não há chave e ela não faz nada.
app.UseEnvGate();
app.UseResponseCompression();
// O FirebaseAuthMiddleware decide pelo atributo do endpoint, então precisa rodar depois do roteamento.
app.UseRouting();
app.UseCors();
app.UseMiddleware<FirebaseAuthMiddleware>();
app.MapControllers();
app.MapHealth();

app.Run();

/// <summary>Exposto para os testes.</summary>
public partial class Program;
