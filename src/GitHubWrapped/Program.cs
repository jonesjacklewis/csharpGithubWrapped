using GitHubWrapped.GitHub;
using GitHubWrapped.Stats;
using DotNetEnv;

Env.TraversePath().Load();


var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN");
var username = Environment.GetEnvironmentVariable("GITHUB_USERNAME");
var yearString = Environment.GetEnvironmentVariable("YEAR");

if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(username) || string.IsNullOrEmpty(yearString))
{
    Console.WriteLine("Missing required environment variables.");
    return;
}

if (!int.TryParse(yearString, out var year))
{
    Console.WriteLine("Invalid year.");
    return;
}

Console.WriteLine("Fetching repositories...");

var client = new GitHubClient(token, username, year);
var repositories = await client.GetRepositories();

StatCalculator calculator = new(repositories);

Console.WriteLine($"Total Contributions: {calculator.GetLongestStreak()}");