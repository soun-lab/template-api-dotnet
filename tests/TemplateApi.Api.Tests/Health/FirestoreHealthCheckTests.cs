using FluentAssertions;
using TemplateApi.Api.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace TemplateApi.Api.Tests.Health;

public class FirestoreHealthCheckTests
{
    private readonly Mock<IFirestoreProbe> _probe = new();
    private readonly ManualTimeProvider _time = new();
    private readonly FirestoreHealthCheck _check;

    public FirestoreHealthCheckTests()
    {
        _check = new FirestoreHealthCheck(_probe.Object, _time, NullLogger<FirestoreHealthCheck>.Instance);
    }

    private Task<HealthCheckResult> Check() => _check.CheckHealthAsync(new HealthCheckContext());

    private void ProbeFails() =>
        _probe.Setup(p => p.PingAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("credencial inválida"));

    [Fact]
    public async Task Healthy_when_firestore_answers()
    {
        var result = await Check();

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Unhealthy_without_leaking_the_error_when_firestore_fails()
    {
        ProbeFails();

        var result = await Check();

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Be("Firestore indisponível");
        result.Exception.Should().BeNull();
    }

    [Fact]
    public async Task Unhealthy_when_firestore_hangs_past_the_timeout()
    {
        _probe.Setup(p => p.PingAsync(It.IsAny<CancellationToken>()))
            .Returns<CancellationToken>(ct => Task.Delay(Timeout.Infinite, ct));

        var result = await Check();

        result.Status.Should().Be(HealthStatus.Unhealthy);
    }

    [Fact]
    public async Task Healthy_result_is_reused_for_30_seconds()
    {
        await Check();
        _time.Advance(FirestoreHealthCheck.HealthyTtl - TimeSpan.FromSeconds(1));
        await Check();

        _probe.Verify(p => p.PingAsync(It.IsAny<CancellationToken>()), Times.Once);

        _time.Advance(TimeSpan.FromSeconds(1));
        await Check();

        _probe.Verify(p => p.PingAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Unhealthy_result_expires_after_5_seconds()
    {
        ProbeFails();
        await Check();

        _probe.Reset();
        _time.Advance(FirestoreHealthCheck.UnhealthyTtl - TimeSpan.FromSeconds(1));
        (await Check()).Status.Should().Be(HealthStatus.Unhealthy);

        _time.Advance(TimeSpan.FromSeconds(1));
        (await Check()).Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Concurrent_checks_share_a_single_read()
    {
        var release = new TaskCompletionSource();
        _probe.Setup(p => p.PingAsync(It.IsAny<CancellationToken>())).Returns(release.Task);

        var checks = Enumerable.Range(0, 5).Select(_ => Check()).ToArray();
        release.SetResult();
        var results = await Task.WhenAll(checks);

        results.Should().OnlyContain(r => r.Status == HealthStatus.Healthy);
        _probe.Verify(p => p.PingAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>Relógio parado que só anda quando o teste manda; os timers continuam reais.</summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 10, 7, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }
}
