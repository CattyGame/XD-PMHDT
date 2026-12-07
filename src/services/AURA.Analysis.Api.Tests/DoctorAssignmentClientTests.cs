using System.Net;
using AURA.Analysis.Api.Upload;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AURA.Analysis.Api.Tests;

public sealed class DoctorAssignmentClientTests
{
    [Fact]
    public async Task Assignment_client_pages_past_500_without_silently_truncating_patients()
    {
        var doctor=Guid.NewGuid();var patients=Enumerable.Range(0,501).Select(_=>Guid.NewGuid()).ToArray();var calls=0;
        var handler=new ServiceReplyHandler { Reply=(request,_,_)=> {
            calls++;
            var query=Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(request.RequestUri!.Query);
            Assert.Equal("200",query["limit"].ToString());
            var offset=int.Parse(query["offset"].ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
                Content=System.Net.Http.Json.JsonContent.Create(new {items=patients.Skip(offset).Take(200)
                    .Select(patient=>new {doctorId=doctor,patientId=patient,status="ACTIVE"}).ToArray()})});
        }};
        using var http=new HttpClient(handler) {BaseAddress=new Uri("http://profile.test")};
        var request=new DefaultHttpContext().Request;request.Headers.Authorization="Bearer fixture-token";
        var found=await new ProfileDoctorAssignmentClient(new ServiceHttpFactory(http))
            .GetActivePatientIdsAsync(request,Guid.NewGuid(),doctor,"large-scope",default);
        Assert.Equal(501,found.Count);Assert.Equal(3,calls);
        Assert.True(patients.ToHashSet().SetEquals(found));
    }

    [Fact]
    public async Task Name_search_is_encoded_and_never_broadens_the_doctor_assignment_scope()
    {
        var doctor=Guid.NewGuid();var patient=Guid.NewGuid();Uri? sent=null;
        var handler=new ServiceReplyHandler { Reply=(request,_,_)=> {
            sent=request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {
                Content=System.Net.Http.Json.JsonContent.Create(new {items=new[] {
                    new {doctorId=doctor,patientId=patient,status="ACTIVE"},
                    new {doctorId=Guid.NewGuid(),patientId=Guid.NewGuid(),status="ACTIVE"},
                    new {doctorId=doctor,patientId=Guid.NewGuid(),status="REVOKED"}
                }})});
        }};
        using var http=new HttpClient(handler) { BaseAddress=new Uri("http://profile.test") };
        var request=new DefaultHttpContext().Request;request.Headers.Authorization="Bearer fixture-token";
        var ids=await new ProfileDoctorAssignmentClient(new ServiceHttpFactory(http))
            .GetActivePatientIdsAsync(request,Guid.NewGuid(),doctor,"name-search",default,"Hoa & An");
        Assert.Equal(new[] {patient},ids);
        Assert.Contains("search=Hoa%20%26%20An",sent!.OriginalString);
    }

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
