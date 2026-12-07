using System.Globalization;
using GitHubWrapped.GitHub;
namespace GitHubWrapped.Stats;

public class StatCalculator(ContributionsCollection contributions)
{
    private ContributionsCollection contributions { get; } = contributions;
    private List<ContributionDay> days { get; } = [.. contributions.ContributionCalendar.Weeks.SelectMany(w => w.ContributionDays)];

    public int GetTotalContributions() => days.Sum(d => d.ContributionCount);
    public DateTime GetBestDay() => days.MaxBy(d => d.ContributionCount)?.Date ?? throw new Exception("No contribution days available");
    public string GetBusiestWeekday() => days
        .GroupBy(d => d.Date.DayOfWeek)
        .OrderByDescending(g => g.Sum(d => d.ContributionCount))
        .FirstOrDefault()?.MaxBy(d => d.ContributionCount)?.Date.DayOfWeek.ToString() ?? throw new Exception("No contribution days available");
    public string GetBusiestMonth() => days
        .GroupBy(d => d.Date.Month)
        .OrderByDescending(g => g.Sum(d => d.ContributionCount))
        .FirstOrDefault()?.MaxBy(d => d.ContributionCount)?.Date.ToString("MMMM") ?? throw new Exception("No contribution days available");
    public string GetTopLanguage() => contributions.CommitContributionsByRepository
        .GroupBy(r => r.Repository.PrimaryLanguage?.Name)
        .OrderByDescending(g => g.Sum(r => r.Contributions.TotalCount))
        .FirstOrDefault()?.Key ?? throw new Exception("No contribution languages available");

    public int GetLongestStreak()
    {
        int longestStreak = 0;
        int currentStreak = 0;
        foreach (var day in days.OrderBy(d => d.Date))
        {
            if (day.ContributionCount > 0)
            {
                currentStreak++;
                longestStreak = Math.Max(longestStreak, currentStreak);
            }
            else
            {
                currentStreak = 0;
            }
        }
        return longestStreak;
    }
}