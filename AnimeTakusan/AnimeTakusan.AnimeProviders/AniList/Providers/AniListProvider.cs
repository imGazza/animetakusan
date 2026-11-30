using System.Net;
using AnimeTakusan.AnimeProviders.AniListSchema;
using AnimeTakusan.Application.DTOs.AnimeProvider.Requests;
using AnimeTakusan.Application.DTOs.AnimeProvider.Responses;
using AnimeTakusan.Application.Interfaces;
using AnimeTakusan.Domain.Exceptions.GraphQLExceptions;
using AnimeTakusan.Infrastructure.Authentication;
using Mapster;
using StrawberryShake;

namespace AnimeTakusan.AnimeProviders.AniList.Providers;

public class AniListProvider : IAnimeProvider
{
    private readonly IAniListClient _client;
    private readonly AniListAuthScope _aniListAuthScope;
    private const string ProviderName = "AniList";

    public AniListProvider(IAniListClient client, AniListAuthScope aniListAuthScope)
    {
        _client = client;
        _aniListAuthScope = aniListAuthScope;
    }

    public async Task<ViewerInfoResponse> GetViewerInfo()
    {
        _aniListAuthScope.AttachToken = true;
        var response = await _client.GetViewer.ExecuteAsync();

        EnsureNoErrors(response);
        return response.Data.Adapt<ViewerInfoResponse>();
    }
    
    public async Task<AnimeDetailResponse> GetAnimeById(int id)
    {
        var response = await _client.GetAnimeById.ExecuteAsync(id);

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimeDetailResponse>();
    }

    public async Task<AnimeBrowseResponse> GetAnimeBrowseSection(AnimeBrowseSectionRequest animeBrowseSectionRequest)
    {
        var response = await _client.GetBrowseSection.ExecuteAsync(
            ParseEnumOrDefault(animeBrowseSectionRequest.Season, MediaSeason.Winter),
            animeBrowseSectionRequest.SeasonYear,
            ParseEnumOrDefault(animeBrowseSectionRequest.NextSeason, MediaSeason.Winter),
            animeBrowseSectionRequest.NextSeasonYear,
            ParseEnumOrDefault(animeBrowseSectionRequest.LastSeason, MediaSeason.Winter),
            animeBrowseSectionRequest.LastSeasonYear
        );

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimeBrowseResponse>();
    }

    public async Task<AnimePageResponse> GetAnime(AnimeFilterRequest animeFilterRequest)
    {
        var response = await _client.GetAnime.ExecuteAsync(
            animeFilterRequest.Page.Page,
            animeFilterRequest.Page.PerPage,
            animeFilterRequest.Filter?.Search,
            ParseEnumOrNull<MediaFormat>(animeFilterRequest.Filter?.Format?.Replace(" ", "")),
            animeFilterRequest.Filter?.GenreIn,
            animeFilterRequest.Filter?.AverageScoreGreater,
            ParseEnumOrNull<MediaSeason>(animeFilterRequest.Filter?.Season),
            animeFilterRequest.Filter?.SeasonYear,
            ParseEnumOrNull<MediaStatus>(animeFilterRequest.Filter?.Status?.Replace(" ", "")),
            new List<MediaSort?> { ParseEnumOrDefault(animeFilterRequest.Sort, MediaSort.PopularityDesc) }
        );

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimePageResponse>();
    }

    public async Task<AnimeUserLibraryResponse> GetUserAnimeLibrary(int aniListUserId)
    {
        _aniListAuthScope.AttachToken = true;

        var response = await _client.GetUserAnimeList.ExecuteAsync(
            aniListUserId
        );

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimeUserLibraryResponse>();
    }

    public async Task<AnimeActivityResponse> GetUserActivity(int aniListUserId)
    {
        _aniListAuthScope.AttachToken = true;

        var response = await _client.GetUserActivity.ExecuteAsync(aniListUserId);

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimeActivityResponse>();
    }

    public async Task<AnimeEntryUpsertResponse> UpsertAnimeEntry(AnimeEntryUpsertRequest upsertRequest)
    {
        _aniListAuthScope.AttachToken = true;

        var response = await _client.UpsertAnimeEntry.ExecuteAsync(
            upsertRequest.StartedAt.Adapt<FuzzyDateInput>(),
            upsertRequest.CompletedAt.Adapt<FuzzyDateInput>(),
            upsertRequest.MediaId,
            ParseEnumOrNull<MediaListStatus>(upsertRequest.Status.ToString()),
            upsertRequest.Progress,
            upsertRequest.Score
        );

        EnsureNoErrors(response);
        return response.Data.Adapt<AnimeEntryUpsertResponse>();
    }

    public async Task<ToggleFavouriteResponse> ToggleFavourite(int animeId)
    {
        _aniListAuthScope.AttachToken = true;

        var response = await _client.ToggleFavourite.ExecuteAsync(animeId);
        
        EnsureNoErrors(response);
        return response.Data.Adapt<ToggleFavouriteResponse>();
    }

    public async Task<DeleteAnimeEntryResponse> DeleteAnimeEntry(int animeEntryId)
    {
        _aniListAuthScope.AttachToken = true;

        var response = await _client.DeleteAnimeEntry.ExecuteAsync(animeEntryId);
        
        EnsureNoErrors(response);
        return response.Data.Adapt<DeleteAnimeEntryResponse>();
    }

    private void EnsureNoErrors(IOperationResult operationResult)
    {
        try
        {
            operationResult.EnsureNoErrors();
        }
        catch (GraphQLClientException)
        {
            throw new GraphQLQueryFailedException(ProviderName, operationResult.Errors
                .Select(e => new GraphQLQueryFailedException.GraphQLQueryFailedError(e.Message, ParseStatusCode(e.Code)))
                .ToList());
        }
    }

    // GraphQL error codes are arbitrary strings (e.g. "NOT_FOUND") and may be null,
    // so fall back to 500 when the code is missing or not a known HttpStatusCode.
    private static HttpStatusCode ParseStatusCode(string code)
    {
        return Enum.TryParse<HttpStatusCode>(code, ignoreCase: true, out var status) && Enum.IsDefined(status)
            ? status
            : HttpStatusCode.InternalServerError;
    }

    private static TEnum ParseEnumOrDefault<TEnum>(string value, TEnum defaultValue) where TEnum : struct, Enum
    {
        return Enum.TryParse<TEnum>(value, ignoreCase: true, out var result) 
            ? result 
            : defaultValue;
    }

    private static TEnum? ParseEnumOrNull<TEnum>(string value) where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return Enum.TryParse<TEnum>(value, ignoreCase: true, out var result) ? result : null;
    }
}
