using System.Net;
using System.Net.Http.Json;
using AURA.Profile.Api.Models;
using AURA.Profile.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

internal static class HttpErrorChecks
{
    internal static async Task RunAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        await using var app = builder.Build();
        app.UseExceptionHandler(ProfileHttpErrors.Options());
        app.MapPatch("/profile", (UpdateProfileRequest body) => Results.Ok(body));
        app.MapGet("/failure", (Func<IResult>)(() => throw new InvalidOperationException("PRIVATE_EXCEPTION_DETAILS")));
        await app.StartAsync();
        using var client = app.GetTestClient();
        foreach (var body in new object[] { new { displayName = "Fixture", roles = new[] { "SYSTEM_ADMIN" } }, new { displayName = 123 } })
        {
            using var response = await client.PatchAsJsonAsync("/profile", body);
            if (response.StatusCode != HttpStatusCode.BadRequest)
                throw new InvalidOperationException($"Malformed JSON must be 400 with the exception handler enabled; got {(int)response.StatusCode}.");
        }
        using var failure = await client.GetAsync("/failure");
        if (failure.StatusCode != HttpStatusCode.InternalServerError || (await failure.Content.ReadAsStringAsync()).Contains("PRIVATE_EXCEPTION_DETAILS"))
            throw new InvalidOperationException("Unexpected server errors must remain a sanitized 500.");
        Console.WriteLine("HTTP ERROR PASS: 2 malformed JSON 400; sanitized server error 500");
    }
}
