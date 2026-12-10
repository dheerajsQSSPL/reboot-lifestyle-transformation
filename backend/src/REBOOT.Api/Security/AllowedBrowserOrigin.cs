using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace REBOOT.Api.Security;

public static class AllowedBrowserOrigin
{
    public static bool IsValid(HttpRequest request, IConfiguration configuration)
    {
        var origin = request.Headers.Origin.ToString();
        if (string.IsNullOrWhiteSpace(origin))
        {
            var referer = request.Headers.Referer.ToString();
            if (!Uri.TryCreate(referer, UriKind.Absolute, out var refererUri))
                return false;

            origin = refererUri.GetLeftPart(UriPartial.Authority);
        }

        if (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri) ||
            !string.Equals(originUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        return allowedOrigins.Any(allowed =>
            Uri.TryCreate(allowed, UriKind.Absolute, out var allowedUri) &&
            string.Equals(
                allowedUri.GetLeftPart(UriPartial.Authority),
                originUri.GetLeftPart(UriPartial.Authority),
                StringComparison.OrdinalIgnoreCase));
    }
}
