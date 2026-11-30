using System.Net;
using AnimeTakusan.Application.DTOs.Common.Responses;
using AnimeTakusan.Application.Interfaces;
using AnimeTakusan.Domain.Exceptions.AniListExceptions;
using AnimeTakusan.Domain.Exceptions.GraphQLExceptions;

namespace AnimeTakusan.API.Handlers.Mappers;

public class AniListExceptionMapper : IExceptionMapper
{
    public bool CanHandle(Exception exception)
    {
        return exception is GraphQLQueryFailedException or GraphQLMissingRequestException or AniListMissingUserException;
    }

    public ExceptionDetails MapException(Exception exception)
    {
        return exception switch
        {
            GraphQLQueryFailedException queryFailed => new ExceptionDetails
            {
                StatusCode = MapUpstreamStatus(queryFailed.Errors.FirstOrDefault()?.Code ?? HttpStatusCode.BadRequest),
                // The provider's own messages (e.g. "AniList: Invalid token"), shown as-is by the UI toasts.
                Message = $"{queryFailed.ProviderName}: {string.Join(", ", queryFailed.Errors.Select(e => e.Message))}"
            },
            GraphQLMissingRequestException => new ExceptionDetails
            {
                StatusCode = HttpStatusCode.BadRequest,
                Message = exception.Message
            },            
            AniListMissingUserException => new ExceptionDetails
            {
                StatusCode = HttpStatusCode.BadRequest,
                Message = exception.Message
            },
            // Should never reach here due to CanHandle check.
            // GlobalExceptionHandler will use default mapping in that case.
            _ => throw new Exception("An AniList provider error occurred.")
        };
    }

    // A 401 from the provider means the user's *AniList* token was rejected, not that our session expired.
    // Returning it as-is would make the UI refresh our JWT and retry, or ask the user to sign in again.
    private static HttpStatusCode MapUpstreamStatus(HttpStatusCode code) =>
        code == HttpStatusCode.Unauthorized ? HttpStatusCode.BadRequest : code;
}
