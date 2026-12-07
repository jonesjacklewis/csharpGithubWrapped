using System.Text.Json;
using GitHubWrapped.Stats;
using GitHubWrapped.Stats;
using GitHubWrapped.GitHub;

namespace GitHubWrapped.Tests;

public class StatCalculatorTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // A real GitHub response for 2026, saved so the tests never touch the network.
    private static ContributionsCollection LoadContributions(string fileName = "2026.json")
    {
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", fileName);
        var json = File.ReadAllText(path);
        var response = JsonSerializer.Deserialize<ApiResponse>(json, JsonOptions);

        return response?.Data?.User.ContributionsCollection
            ?? throw new InvalidOperationException($"{fileName} has no contributions data");
    }

    [Fact]
    public void GetTotalContributions_SumsEveryDayInTheCalendar()
    {
        var calculator = new StatCalculator(LoadContributions());

        Assert.Equal(65, calculator.GetTotalContributions());
    }

    [Fact]
    public void GetBestDay_ReturnsCorrectDay()
    {
        var calculator = new StatCalculator(LoadContributions());
        var expected = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc);

        Assert.Equal(expected, calculator.GetBestDay());
    }

    [Fact]
    public void GetBusiestWeekday_ReturnsCorrectDay()
    {
        var calculator = new StatCalculator(LoadContributions());

        Assert.Equal("Friday", calculator.GetBusiestWeekday());
    }

    [Fact]
    public void GetBusiestMonth_ReturnsCorrectMonth()
    {
        var calculator = new StatCalculator(LoadContributions());

        Assert.Equal("December", calculator.GetBusiestMonth());
    }

    [Fact]
    public void GetTopLanguage_ReturnsCorrectLanguage()
    {
        var calculator = new StatCalculator(LoadContributions());

        Assert.Equal("Go", calculator.GetTopLanguage());
    }

    [Fact]
    public void GetLongestStreak_ReturnsCorrectValue()
    {
        var calculator = new StatCalculator(LoadContributions());

        Assert.Equal(4, calculator.GetLongestStreak());
    }
}
