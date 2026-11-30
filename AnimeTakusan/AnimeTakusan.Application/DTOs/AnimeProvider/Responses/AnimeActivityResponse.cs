namespace AnimeTakusan.Application.DTOs.AnimeProvider.Responses;

/// <summary>
/// The user's most recent anime list activities (newest first), as recorded by the provider.
/// </summary>
public record AnimeActivityResponse
{
    public List<AnimeActivity> Activities { get; init; }
}

public record AnimeActivity
{
    public int Id { get; init; }

    /// <summary>
    /// Provider's free-text action, e.g. "watched episode", "completed", "plans to watch",
    /// "paused watching", "dropped", "rewatched episode", "rewatched".
    /// </summary>
    public string Status { get; init; }

    /// <summary>
    /// Episode or merged episode range ("8", "5 - 6"). Only meaningful for episode actions, may be null.
    /// </summary>
    public string Progress { get; init; }

    /// <summary>Unix timestamp (seconds).</summary>
    public int CreatedAt { get; init; }

    public ActivityMedia Media { get; init; }
}

public record ActivityMedia
{
    public int Id { get; init; }
    public Title Title { get; init; }
    public CoverImage CoverImage { get; init; }
}
