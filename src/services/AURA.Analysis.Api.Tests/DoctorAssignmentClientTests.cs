using System.Net;
using AURA.Analysis.Api.Upload;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class DoctorAssignmentClientTests
{
    [Theory]
    [InlineData(401, 401, false)]
    [InlineData(403, 403, false)]
    [InlineData(404, 404, false)]
    [InlineData(500, 503, true)]
    public async Task Authority_denials_are_terminal_and_only_dependency_failures_are_retryable(int upstream, int expected, bool retryable)
    {
        var handler = new ServiceReplyHandler { Reply = (_, _, _) => Task.FromResult(new HttpResponseMessage((HttpStatusCode)upstream)) };
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://profile.test") };
        var request = new DefaultHttpContext().Request;
        request.Headers.Authorization = "Bearer fixture-token";
        var client = new ProfileDoctorAssignmentClient(new ServiceHttpFactory(http));
        var error = await Assert.ThrowsAsync<UploadFailure>(() => client.GetActivePatientIdsAsync(request, Guid.NewGuid(), Guid.NewGuid(), "assignment-check", default));
        Assert.Equal(expected, error.Status);
        Assert.Equal(retryable, error.Retryable);
    }
}
