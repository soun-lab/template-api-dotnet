using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TemplateApi.Api.Health;

/// <summary>
/// Checa o Firestore e guarda o resultado por um tempo curto, para que probes frequentes do
/// Cloud Run não virem uma leitura cobrada a cada chamada.
/// </summary>
public sealed class FirestoreHealthCheck(
    IFirestoreProbe probe,
    TimeProvider time,
    ILogger<FirestoreHealthCheck> logger) : IHealthCheck, IDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan HealthyTtl = TimeSpan.FromSeconds(30);
    // Falha expira mais rápido, para a instância voltar logo quando o Firestore se recuperar.
    public static readonly TimeSpan UnhealthyTtl = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private HealthCheckResult? _cached;
    private DateTimeOffset _expiresAt;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (TryGetCached(out var cached))
            return cached;

        // Chamadas simultâneas esperam a mesma leitura em vez de cada uma ir ao banco.
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetCached(out cached))
                return cached;

            var result = await PingAsync(cancellationToken);
            _cached = result;
            _expiresAt = time.GetUtcNow() + (result.Status == HealthStatus.Healthy ? HealthyTtl : UnhealthyTtl);
            return result;
        }
        finally
        {
            _lock.Release();
        }
    }

    private bool TryGetCached(out HealthCheckResult result)
    {
        result = _cached ?? default;
        return _cached is not null && time.GetUtcNow() < _expiresAt;
    }

    private async Task<HealthCheckResult> PingAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            await probe.PingAsync(timeout.Token);
            return HealthCheckResult.Healthy();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Healthcheck: Firestore não respondeu.");
            return HealthCheckResult.Unhealthy("Firestore indisponível");
        }
    }

    public void Dispose() => _lock.Dispose();
}
