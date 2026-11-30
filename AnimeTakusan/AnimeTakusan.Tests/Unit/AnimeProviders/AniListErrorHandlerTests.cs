using System.Net;
using System.Text;
using AnimeTakusan.AnimeProviders.AniList.Helpers.HttpHandlers;
using AnimeTakusan.Domain.Exceptions.GraphQLExceptions;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace AnimeTakusan.Tests.Unit.AnimeProviders;

public class AniListErrorHandlerTests
{
    private static HttpMessageInvoker CreateInvoker(HttpStatusCode status, string body, string mediaType = "application/json")
    {
        var handler = new AniListErrorHandler(NullLogger<AniListErrorHandler>.Instance)
        {
            InnerHandler = new StubHandler(() => new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, mediaType)
            })
        };
        return new HttpMessageInvoker(handler);
    }

    private static Task<HttpResponseMessage> Send(HttpMessageInvoker invoker) =>
        invoker.SendAsync(new HttpRequestMessage(HttpMethod.Post, "https://graphql.anilist.co"), CancellationToken.None);

    [Fact(DisplayName = "AniListErrorHandler should pass successful responses through untouched")]
    public async Task SendAsync_Success_ReturnsResponse()
    {
        using var invoker = CreateInvoker(HttpStatusCode.OK, "{\"data\":{}}");

        var response = await Send(invoker);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Be("{\"data\":{}}");
    }

    [Fact(DisplayName = "AniListErrorHandler should surface AniList's error message and status")]
    public async Task SendAsync_AniListErrorBody_ThrowsWithAniListMessage()
    {
        using var invoker = CreateInvoker(HttpStatusCode.BadRequest,
            "{\"errors\":[{\"message\":\"Invalid token\",\"status\":400,\"locations\":[{\"line\":1,\"column\":1}]}],\"data\":null}");

        var act = async () => await Send(invoker);

        var exception = (await act.Should().ThrowAsync<GraphQLQueryFailedException>()).Which;
        exception.ProviderName.Should().Be("AniList");
        exception.Errors.Should().ContainSingle()
            .Which.Should().Be(new GraphQLQueryFailedException.GraphQLQueryFailedError("Invalid token", HttpStatusCode.BadRequest));
    }

    [Fact(DisplayName = "AniListErrorHandler should keep every AniList error message")]
    public async Task SendAsync_MultipleErrors_KeepsAll()
    {
        using var invoker = CreateInvoker(HttpStatusCode.BadRequest,
            "{\"errors\":[{\"message\":\"First\",\"status\":400},{\"message\":\"Second\",\"status\":404}]}");

        var act = async () => await Send(invoker);

        var exception = (await act.Should().ThrowAsync<GraphQLQueryFailedException>()).Which;
        exception.Errors.Select(e => e.Message).Should().Equal("First", "Second");
        exception.Errors.Select(e => e.Code).Should().Equal(HttpStatusCode.BadRequest, HttpStatusCode.NotFound);
    }

    [Fact(DisplayName = "AniListErrorHandler should fall back to the HTTP status when the body is not AniList JSON")]
    public async Task SendAsync_NonJsonBody_FallsBackToHttpStatus()
    {
        using var invoker = CreateInvoker(HttpStatusCode.BadGateway, "<html>Bad gateway</html>", "text/html");

        var act = async () => await Send(invoker);

        var exception = (await act.Should().ThrowAsync<GraphQLQueryFailedException>()).Which;
        exception.Errors.Should().ContainSingle()
            .Which.Code.Should().Be(HttpStatusCode.BadGateway);
        exception.Errors[0].Message.Should().Contain("502");
    }

    [Fact(DisplayName = "AniListErrorHandler should use the HTTP status when an error has no status field")]
    public async Task SendAsync_ErrorWithoutStatus_UsesHttpStatus()
    {
        using var invoker = CreateInvoker(HttpStatusCode.TooManyRequests, "{\"errors\":[{\"message\":\"Too Many Requests.\"}]}");

        var act = async () => await Send(invoker);

        var exception = (await act.Should().ThrowAsync<GraphQLQueryFailedException>()).Which;
        exception.Errors.Should().ContainSingle()
            .Which.Should().Be(new GraphQLQueryFailedException.GraphQLQueryFailedError("Too Many Requests.", HttpStatusCode.TooManyRequests));
    }

    private sealed class StubHandler(Func<HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory());
    }
}
