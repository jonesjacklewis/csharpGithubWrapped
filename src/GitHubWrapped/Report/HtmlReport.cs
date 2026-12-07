using System.Globalization;
using System.Net;
using System.Text;
using GitHubWrapped.GitHub;
using GitHubWrapped.Stats;

namespace GitHubWrapped.Report;

/// <summary>
/// Builds a single, self-contained HTML page (inline CSS, no JavaScript)
/// with the year's stats, a contribution heatmap, languages and new repos.
/// </summary>
public class HtmlReport(string username, int year, ContributionsCollection contributions)
{
    // Invariant culture keeps month/day names in English and decimals as "12.5",
    // which matters for CSS widths whatever the machine's locale is.
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    private readonly StatCalculator stats = new(contributions);

    private List<ContributionDay> Days =>
        [.. contributions.ContributionCalendar.Weeks.SelectMany(w => w.ContributionDays)];

    public string Render()
    {
        var user = Encode(username);
        var generated = DateTime.Now.ToString("d MMMM yyyy", Culture);

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>@{{user}} · {{year}} Wrapped</title>
            <style>
            {{Css}}
            </style>
            </head>
            <body>
            <main>
              <header>
                <p class="eyebrow">GitHub Wrapped</p>
                <h1>@{{user}}'s <span class="accent">{{year}}</span></h1>
                <p class="lede">{{RenderLede()}}</p>
              </header>

              <section class="cards">
            {{RenderCards()}}
              </section>

              <section class="panel">
                <h2>Contributions</h2>
            {{RenderHeatmap()}}
              </section>

              <div class="split">
                <section class="panel">
                  <h2>Languages</h2>
            {{RenderLanguages()}}
                </section>

                <section class="panel">
                  <h2>New repositories</h2>
            {{RenderRepositories()}}
                </section>
              </div>

              <footer>Generated {{generated}} with GitHub Wrapped</footer>
            </main>
            </body>
            </html>
            """;
    }

    private string RenderLede()
    {
        var total = stats.GetTotalContributions();
        var activeDays = Days.Count(d => d.ContributionCount > 0);

        return $"<strong>{total.ToString("N0", Culture)}</strong> {Plural(total, "contribution")} " +
               $"across <strong>{activeDays}</strong> {Plural(activeDays, "day")}.";
    }

    private string RenderCards()
    {
        var days = Days;

        var bestDate = stats.GetBestDay();
        var bestCount = days.First(d => d.Date == bestDate).ContributionCount;

        var weekday = stats.GetBusiestWeekday();
        var weekdayCount = days
            .Where(d => d.Date.DayOfWeek.ToString() == weekday)
            .Sum(d => d.ContributionCount);

        var month = stats.GetBusiestMonth();
        var monthCount = days
            .Where(d => d.Date.ToString("MMMM", Culture) == month)
            .Sum(d => d.ContributionCount);

        var streak = stats.GetLongestStreak();

        var hasLanguages = contributions.CommitContributionsByRepository
            .Any(r => r.Repository.PrimaryLanguage is not null);
        var topLanguage = hasLanguages ? stats.GetTopLanguage() : "—";
        var topLanguageCommits = contributions.CommitContributionsByRepository
            .Where(r => r.Repository.PrimaryLanguage?.Name == topLanguage)
            .Sum(r => r.Contributions.TotalCount);

        var created = contributions.RepositoryContributions.TotalCount;

        return string.Join("\n",
            Card("Longest streak", $"{streak} {Plural(streak, "day")}", "in a row"),
            Card("Best day", bestDate.ToString("d MMM", Culture), $"{bestCount} {Plural(bestCount, "contribution")} on a {bestDate.ToString("dddd", Culture)}"),
            Card("Busiest weekday", weekday, $"{weekdayCount} {Plural(weekdayCount, "contribution")}"),
            Card("Busiest month", month, $"{monthCount} {Plural(monthCount, "contribution")}"),
            Card("Top language", topLanguage, hasLanguages ? $"{topLanguageCommits} {Plural(topLanguageCommits, "commit")}" : "no commits yet"),
            Card("New repos", created.ToString(Culture), $"created in {year}"));
    }

    private static string Card(string label, string value, string detail) => $"""
            <div class="card">
              <p class="label">{Encode(label)}</p>
              <p class="value">{Encode(value)}</p>
              <p class="detail">{Encode(detail)}</p>
            </div>
        """;

    private string RenderHeatmap()
    {
        var weeks = contributions.ContributionCalendar.Weeks;
        if (weeks.Count == 0 || weeks[0].ContributionDays.Count == 0)
            return "<p class=\"empty-note\">No contribution data.</p>";

        // Month labels sit above the first week that contains the 1st of that month.
        var months = new StringBuilder();
        for (var w = 0; w < weeks.Count; w++)
        {
            var first = weeks[w].ContributionDays.FirstOrDefault(d => d.Date.Day == 1);
            if (first is not null)
                months.Append($"<span style=\"grid-column: {w + 1}\">{first.Date.ToString("MMM", Culture)}</span>");
        }

        var cells = new StringBuilder();

        // Weeks run Sunday to Saturday. If the year doesn't start on a Sunday,
        // pad the first column with blanks so every day lands on the right row.
        var padding = (int)weeks[0].ContributionDays[0].Date.DayOfWeek;
        for (var i = 0; i < padding; i++)
            cells.Append("<div class=\"day empty\"></div>");

        foreach (var day in weeks.SelectMany(w => w.ContributionDays))
        {
            var title = $"{day.Date.ToString("ddd d MMM", Culture)}: {day.ContributionCount} {Plural(day.ContributionCount, "contribution")}";
            cells.Append($"<div class=\"day l{Level(day.ContributionLevel)}\" title=\"{title}\"></div>");
        }

        return $"""
                <div class="heatmap-scroll">
                  <div class="heatmap-grid" style="--weeks: {weeks.Count}">
                    <div></div>
                    <div class="months">{months}</div>
                    <div class="weekdays"><span></span><span>Mon</span><span></span><span>Wed</span><span></span><span>Fri</span><span></span></div>
                    <div class="heatmap">{cells}</div>
                  </div>
                </div>
                <div class="legend">Less <i class="day l0"></i><i class="day l1"></i><i class="day l2"></i><i class="day l3"></i><i class="day l4"></i> More</div>
            """;
    }

    private string RenderLanguages()
    {
        var languages = contributions.CommitContributionsByRepository
            .GroupBy(r => r.Repository.PrimaryLanguage?.Name ?? "Other")
            .Select(g => (Name: g.Key, Commits: g.Sum(r => r.Contributions.TotalCount)))
            .Where(l => l.Commits > 0)
            .OrderByDescending(l => l.Commits)
            .ToList();

        if (languages.Count == 0)
            return "<p class=\"empty-note\">No commits this year.</p>";

        var total = languages.Sum(l => l.Commits);
        var bar = new StringBuilder();
        var list = new StringBuilder();

        foreach (var (name, commits) in languages)
        {
            var percent = commits * 100.0 / total;
            var width = percent.ToString("0.##", Culture);
            var colour = LanguageColour(name);

            bar.Append($"<span style=\"width: {width}%; background: {colour}\" title=\"{Encode(name)}: {width}%\"></span>");
            list.Append($"<li><i style=\"background: {colour}\"></i><span class=\"name\">{Encode(name)}</span>" +
                        $"<span class=\"count\">{commits} {Plural(commits, "commit")} · {percent.ToString("0", Culture)}%</span></li>");
        }

        return $"""
                  <div class="language-bar">{bar}</div>
                  <ul class="languages">{list}</ul>
            """;
    }

    private string RenderRepositories()
    {
        var repos = contributions.RepositoryContributions.Nodes
            .OrderBy(n => n.OccurredAt)
            .ToList();

        if (repos.Count == 0)
            return "<p class=\"empty-note\">No new repositories this year.</p>";

        var list = new StringBuilder();
        foreach (var node in repos)
        {
            var repo = node.Repository;
            var language = repo.PrimaryLanguage?.Name;
            var languageTag = language is null
                ? ""
                : $"<span class=\"tag\"><i style=\"background: {LanguageColour(language)}\"></i>{Encode(language)}</span>";

            list.Append($"<li><a href=\"{Encode(repo.Url)}\">{Encode(repo.Name)}</a>{languageTag}" +
                        $"<span class=\"date\">{node.OccurredAt.ToString("d MMM", Culture)}</span></li>");
        }

        return $"""
                  <ul class="repos">{list}</ul>
            """;
    }

    // GitHub's contributionLevel enum → 0–4, used as the CSS class l0–l4.
    private static int Level(string contributionLevel) => contributionLevel switch
    {
        "FIRST_QUARTILE" => 1,
        "SECOND_QUARTILE" => 2,
        "THIRD_QUARTILE" => 3,
        "FOURTH_QUARTILE" => 4,
        _ => 0,
    };

    // The colours GitHub uses for these languages, with a neutral grey for anything else.
    private static string LanguageColour(string language) => language switch
    {
        "C#" => "#178600",
        "Go" => "#00ADD8",
        "Python" => "#3572A5",
        "Rust" => "#dea584",
        "Ruby" => "#701516",
        "Java" => "#b07219",
        "TypeScript" => "#3178c6",
        "JavaScript" => "#f1e05a",
        "HTML" => "#e34c26",
        "CSS" => "#663399",
        "Shell" => "#89e051",
        _ => "#8b949e",
    };

    private static string Plural(int count, string word) => count == 1 ? word : word + "s";

    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    private const string Css = """
        :root {
          --bg: #0d1117;
          --panel: #161b22;
          --border: #30363d;
          --text: #e6edf3;
          --muted: #8b949e;
          --accent: #39d353;
          --l0: #21262d;
          --l1: #0e4429;
          --l2: #006d32;
          --l3: #26a641;
          --l4: #39d353;
          --cell: 11px;
          --gap: 3px;
        }
        * { box-sizing: border-box; }
        body {
          margin: 0;
          background: var(--bg);
          color: var(--text);
          font: 15px/1.5 -apple-system, BlinkMacSystemFont, "Segoe UI", Helvetica, Arial, sans-serif;
        }
        main { max-width: 960px; margin: 0 auto; padding: 48px 24px; }
        header { margin-bottom: 32px; }
        .eyebrow {
          margin: 0;
          color: var(--muted);
          font-size: 13px;
          letter-spacing: 0.12em;
          text-transform: uppercase;
        }
        h1 { margin: 4px 0 8px; font-size: clamp(32px, 6vw, 52px); line-height: 1.1; }
        .accent { color: var(--accent); }
        .lede { margin: 0; color: var(--muted); font-size: 18px; }
        .lede strong { color: var(--text); }
        h2 { margin: 0 0 16px; font-size: 16px; font-weight: 600; }

        .cards {
          display: grid;
          grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
          gap: 12px;
          margin-bottom: 16px;
        }
        .card, .panel {
          background: var(--panel);
          border: 1px solid var(--border);
          border-radius: 12px;
        }
        .card { padding: 16px 18px; }
        .card p { margin: 0; }
        .card .label { color: var(--muted); font-size: 13px; }
        .card .value { margin: 4px 0 2px; font-size: 26px; font-weight: 700; }
        .card .detail { color: var(--muted); font-size: 13px; }

        .panel { padding: 20px 22px; margin-bottom: 16px; }
        .split { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 16px; }
        .split .panel { margin-bottom: 0; }

        .heatmap-scroll { overflow-x: auto; padding-bottom: 4px; }
        .heatmap-grid {
          display: grid;
          grid-template-columns: auto max-content;
          column-gap: 8px;
          row-gap: 4px;
          width: max-content;
        }
        .months {
          display: grid;
          grid-template-columns: repeat(var(--weeks), var(--cell));
          gap: var(--gap);
          height: 15px;
          color: var(--muted);
          font-size: 11px;
        }
        .months span { white-space: nowrap; }
        .weekdays {
          display: grid;
          grid-template-rows: repeat(7, var(--cell));
          gap: var(--gap);
          color: var(--muted);
          font-size: 10px;
          line-height: var(--cell);
        }
        .heatmap {
          display: grid;
          grid-template-rows: repeat(7, var(--cell));
          grid-auto-columns: var(--cell);
          grid-auto-flow: column;
          gap: var(--gap);
        }
        .day {
          display: inline-block;
          width: var(--cell);
          height: var(--cell);
          border-radius: 2px;
          background: var(--l0);
        }
        .day.empty { background: transparent; }
        .l1 { background: var(--l1); }
        .l2 { background: var(--l2); }
        .l3 { background: var(--l3); }
        .l4 { background: var(--l4); }
        .legend {
          display: flex;
          align-items: center;
          justify-content: flex-end;
          gap: 3px;
          margin-top: 10px;
          color: var(--muted);
          font-size: 12px;
        }
        .legend .day { margin: 0 1px; }

        .language-bar {
          display: flex;
          height: 10px;
          overflow: hidden;
          border-radius: 5px;
          background: var(--l0);
          margin-bottom: 14px;
        }
        .language-bar span { display: block; height: 100%; }
        ul { list-style: none; margin: 0; padding: 0; }
        .languages li, .repos li {
          display: flex;
          align-items: center;
          gap: 8px;
          padding: 6px 0;
          border-top: 1px solid var(--border);
          font-size: 14px;
        }
        .languages li:first-child, .repos li:first-child { border-top: none; }
        .languages i, .tag i {
          display: inline-block;
          width: 10px;
          height: 10px;
          border-radius: 50%;
          flex-shrink: 0;
        }
        .languages .name { flex: 1; }
        .languages .count, .repos .date { color: var(--muted); font-size: 13px; }
        .repos a { color: #58a6ff; text-decoration: none; font-weight: 600; }
        .repos a:hover { text-decoration: underline; }
        .repos .tag {
          display: inline-flex;
          align-items: center;
          gap: 5px;
          color: var(--muted);
          font-size: 12px;
          flex: 1;
        }
        .repos .date { margin-left: auto; }
        .empty-note { margin: 0; color: var(--muted); }

        footer { margin-top: 32px; color: var(--muted); font-size: 12px; text-align: center; }
        """;
}
