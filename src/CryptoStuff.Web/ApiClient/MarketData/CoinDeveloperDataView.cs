namespace CryptoStuff.Web.ApiClient.MarketData;

/// <summary>What <c>GET /coins/{coin}/developer-data</c> answers; each figure is null when the provider reports none.</summary>
public sealed record CoinDeveloperDataView
{
    /// <summary>The coin's id.</summary>
    public required string Id { get; init; }

    /// <summary>The coin's ticker symbol.</summary>
    public required string Symbol { get; init; }

    /// <summary>The coin's display name.</summary>
    public required string Name { get; init; }

    /// <summary>The repository's forks.</summary>
    public required int? Forks { get; init; }

    /// <summary>The repository's stars.</summary>
    public required int? Stars { get; init; }

    /// <summary>The repository's subscribers.</summary>
    public required int? Subscribers { get; init; }

    /// <summary>Every issue ever opened.</summary>
    public required int? TotalIssues { get; init; }

    /// <summary>The issues closed since.</summary>
    public required int? ClosedIssues { get; init; }

    /// <summary>The pull requests merged.</summary>
    public required int? PullRequestsMerged { get; init; }

    /// <summary>The people who contributed pull requests.</summary>
    public required int? PullRequestContributors { get; init; }

    /// <summary>The commits of the last four weeks.</summary>
    public required int? CommitCount4Weeks { get; init; }

    /// <summary>The lines added in the last four weeks.</summary>
    public required int? CodeAdditionsLast4Weeks { get; init; }

    /// <summary>The lines deleted in the last four weeks.</summary>
    public required int? CodeDeletionsLast4Weeks { get; init; }
}
