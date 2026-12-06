using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AURA.Profile.Api;

public static class ProfileHttpErrors
{
    public static ExceptionHandlerOptions Options() => new()
    {
        // Minimal API JSON binding may throw before the endpoint can return a validation error.
        StatusCodeSelector = error => error is BadHttpRequestException request ? request.StatusCode : 500
    };
}
