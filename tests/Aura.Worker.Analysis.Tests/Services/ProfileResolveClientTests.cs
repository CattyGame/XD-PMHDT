using System.Net;
using Aura.Worker.Analysis.Configuration;
using Aura.Worker.Analysis.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace Aura.Worker.Analysis.Tests.Services;

public class ProfileResolveClientTests
{
    [Theory]
    [InlineData(408, true)]
    [InlineData(429, true)]
    [InlineData(503, true)]
    [InlineData(403, false)]
    public async Task Dependency_status_is_distinct_from_revocation(int status, bool transient)
    {
        var client = Create(new Handler(_ => Task.FromResult(new HttpResponseMessage((HttpStatusCode)status))));
        var decision = await client.RecheckAccessAsync(Context(), "ANALYSIS_READ", default);
        Assert.False(decision.Allowed);
        Assert.Equal(transient, decision.IsTransientError);
    }

    [Fact]
    public async Task Http_timeout_is_transient_and_does_not_revoke_assignment()
    {
        var client = Create(new Handler(_ => throw new TaskCanceledException("Dependency timeout")));
        var decision = await client.RecheckAccessAsync(Context(), "ANALYSIS_READ", default);
        Assert.False(decision.Allowed);
        Assert.True(decision.IsTransientError);
    }

    [Fact]
    public async Task Caller_cancellation_propagates_without_an_authority_decision()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var client = Create(new Handler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK))));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.RecheckAccessAsync(Context(), "ANALYSIS_READ", cancellation.Token));
    }

    private static WorkerAccessContext Context() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
    private static ProfileResolveClient Create(HttpMessageHandler handler)
    {
        var tokens = new Mock<IServiceTokenProvider>();
        tokens.Setup(x => x.GetTokenAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync("test-machine-token");
        return new ProfileResolveClient(new HttpClient(handler), Options.Create(new ProfileClientOptions()), tokens.Object, NullLogger<ProfileResolveClient>.Instance);
    }
    private sealed class Handler(Func<CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => send(ct);
    }
}
