using System.Diagnostics.CodeAnalysis;
using System.Text;
using DotNetEnv;
using GitHubWrapped.GitHub;
using GitHubWrapped.Stats;
using GitHubWrapped.Report;

static int GetYear()
{
    Console.Write("Enter year: ");
    return int.Parse(Console.ReadLine() ?? throw new InvalidOperationException("Year is missing."));
}

Env.TraversePath().Load();

string USERNAME = Environment.GetEnvironmentVariable("GITHUB_USERNAME") ?? throw new InvalidOperationException("GITHUB_USERNAME is missing.");
string TOKEN = Environment.GetEnvironmentVariable("GITHUB_TOKEN") ?? throw new InvalidOperationException("GITHUB_TOKEN is missing.");

if (string.IsNullOrEmpty(USERNAME))
    throw new InvalidOperationException("GITHUB_USERNAME is missing.");
if (string.IsNullOrEmpty(TOKEN))
    throw new InvalidOperationException("GITHUB_TOKEN is missing.");

int year = GetYear();

if (year <= 0)
    throw new InvalidOperationException("Year must be a positive integer.");
if (year > DateTime.Now.Year)
    throw new InvalidOperationException("Year cannot be in the future.");

var client = new GitHubClient(USERNAME, TOKEN, year);

Console.WriteLine($"Fetching repositories for {USERNAME} in {year}...");
var repoData = await client.GetRepositories();

var StatCalculator = new StatCalculator(repoData);

Console.WriteLine($"Total contributions: {StatCalculator.GetTotalContributions()}");
Console.WriteLine($"Best day: {StatCalculator.GetBestDay():dddd d MMMM}");
Console.WriteLine($"Busiest weekday: {StatCalculator.GetBusiestWeekday()}");
Console.WriteLine($"Busiest month: {StatCalculator.GetBusiestMonth()}");
Console.WriteLine($"Top language: {StatCalculator.GetTopLanguage()}");
Console.WriteLine($"Longest streak: {StatCalculator.GetLongestStreak()}");

var htmlReport = new HtmlReport(USERNAME, year, repoData);

var reportPath = Path.GetFullPath($"github_wrapped_{USERNAME}_{year}.html");
File.WriteAllText(reportPath, htmlReport.Render());

Console.WriteLine();
Console.WriteLine($"Saved your Wrapped page to {reportPath}");
