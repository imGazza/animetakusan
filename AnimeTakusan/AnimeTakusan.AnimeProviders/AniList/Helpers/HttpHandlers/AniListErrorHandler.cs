using System.Net;
using System.Text.Json;
using AnimeTakusan.Domain.Exceptions.GraphQLExceptions;
using Microsoft.Extensions.Logging;
using static AnimeTakusan.Domain.Exceptions.GraphQLExceptions.GraphQLQueryFailedException;

namespace AnimeTakusan.AnimeProviders.AniList.Helpers.HttpHandlers;

/// <summary>
/// Surfaces the error AniList sends back on non-success responses.
/// StrawberryShake discards the response body when the status code is not 2xx and only reports
/// a generic "Response status code does not indicate success" error, losing AniList's real reason
/// (e.g. "Invalid token"). This handler reads the body, logs it and throws a
/// <see cref="GraphQLQueryFailedException"/> carrying AniList's messages and status codes.
/// </summary>
public class AniListErrorHandler : DelegatingHandler
{
    private const string ProviderName = "AniList";

    private readonly ILogger<AniListErrorHandler> _logger;

    public AniListErrorHandler(ILogger<AniListErrorHandler> logger)
    {
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            var errors = ParseErrors(body, response.StatusCode, response.ReasonPhrase);

            _logger.LogWarning(
                "AniList responded with {StatusCode}: {AniListErrors}",
                (int)response.StatusCode,
                string.Join(", ", errors.Select(e => e.Message)));

            throw new GraphQLQueryFailedException(ProviderName, errors);
        }
    }

    /// <summary>
    /// Parses AniList's error payload: <c>{"errors":[{"message":"Invalid token","status":400}]}</c>.
    /// Falls back to the HTTP status when the body is missing or not in that shape.
    /// </summary>
    internal static List<GraphQLQueryFailedError> ParseErrors(string body, HttpStatusCode statusCode, string reasonPhrase)
    {
        var errors = new List<GraphQLQueryFailedError>();

        try
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                using var doc = JsonDocument.Parse(body);

                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("errors", out var errorsElement) &&
                    errorsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var error in errorsElement.EnumerateArray())
                    {
                        var message = error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String
                            ? m.GetString()
                            : null;

                        if (string.IsNullOrWhiteSpace(message))
                            continue;

                        var code = error.TryGetProperty("status", out var s) &&
                                   s.ValueKind == JsonValueKind.Number &&
                                   s.TryGetInt32(out var status) &&
                                   Enum.IsDefined(typeof(HttpStatusCode), status)
                            ? (HttpStatusCode)status
                            : statusCode;

                        errors.Add(new GraphQLQueryFailedError(message, code));
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Not a JSON payload (e.g. an HTML error page from a proxy): use the fallback below.
        }

        if (errors.Count == 0)
        {
            var reason = string.IsNullOrWhiteSpace(reasonPhrase) ? statusCode.ToString() : reasonPhrase;
            errors.Add(new GraphQLQueryFailedError($"request failed with status {(int)statusCode} ({reason})", statusCode));
        }

        return errors;
    }
}
