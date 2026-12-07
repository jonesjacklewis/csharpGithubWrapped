namespace GitHubWrapped.GitHub;

public class ApiResponse
{
    public Data? Data { get; set; }
    public List<GraphQLError>? Errors { get; set; }
}

public class Data
{
    public required User User { get; set; }
}

public class User
{
    public required ContributionsCollection ContributionsCollection { get; set; }
}

public class ContributionsCollection
{
    public int TotalCommitContributions { get; set; }
    public int TotalPullRequestContributions { get; set; }
    public int TotalIssueContributions { get; set; }
    public int RestrictedContributionsCount { get; set; }
    public required ContributionCalendar ContributionCalendar { get; set; }
    public required RepositoryContributions RepositoryContributions { get; set; }
    public List<CommitContributionsByRepository> CommitContributionsByRepository { get; set; } = [];
}

public class ContributionCalendar
{
    public int TotalContributions { get; set; }
    public List<Week> Weeks { get; set; } = [];
}

public class Week
{
    public List<ContributionDay> ContributionDays { get; set; } = [];
}

public class ContributionDay
{
    public DateTime Date { get; set; }
    public int ContributionCount { get; set; }
    public string ContributionLevel { get; set; } = "";
}

public class RepositoryContributions
{
    public int TotalCount { get; set; }
    public List<Node> Nodes { get; set; } = [];
}

public class Node
{
    public DateTime OccurredAt { get; set; }
    public required Repository Repository { get; set; }
}

public class Repository
{
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public PrimaryLanguage? PrimaryLanguage { get; set; }
}

public class PrimaryLanguage
{
    public string Name { get; set; } = "";
}

public class CommitContributionsByRepository
{
    public required Contribution Contributions { get; set; }
    public required Repository Repository { get; set; }
}

public class Contribution
{
    public int TotalCount { get; set; }
}

public class GraphQLError
{
    public string Message { get; set; } = "";
}