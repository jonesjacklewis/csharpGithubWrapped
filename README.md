# GitHub Wrapped

**Your year on GitHub, summed up.** A C# console app that pulls a year of your contributions from the GitHub GraphQL API and turns them into stats (your best day, your longest streak, what you wrote the most of) plus a shareable page with a GitHub-style contribution heatmap.

![The GitHub Wrapped page for 2026](docs/screenshot.png)

```text
$ dotnet run --project src/GitHubWrapped
Enter year: 2026
Fetching repositories for jonesjacklewis in 2026...
Total contributions: 65
Best day: Friday 4 December
Busiest weekday: Friday
Busiest month: December
Top language: Go
Longest streak: 4

Saved your Wrapped page to /Users/you/github-wrapped/github_wrapped_jonesjacklewis_2026.html
```

## Features

- ⭐ **Console report**: total contributions, best day, busiest weekday, busiest month, top language and longest streak for any year
- ⭐⭐ **Shareable HTML page**: one self-contained file (inline CSS, no JavaScript) with:
  - stat cards for the year
  - a GitHub-style **contribution heatmap**, with month labels and hover tooltips
  - a **language breakdown** bar using GitHub's language colours
  - the **repositories you created** that year
- **One API call**: a single GraphQL query fetches everything for the year
- **Tested offline**: the stats are tested against a saved real response, so the tests never touch the network

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- A GitHub **fine-grained personal access token**

### Creating a token

1. Go to **GitHub → Settings → Developer settings → Personal access tokens → Fine-grained tokens** and choose **Generate new token**.
2. Under **Repository access**, choose **Public repositories (read-only)**.
3. No extra permissions are needed. Public contribution data is readable with the default access.
4. Pick a short expiry (30 days is plenty) and generate it.

Your contribution calendar will include private contributions only if you've turned on *"Include private contributions on my profile"* in your GitHub profile settings.

## Setup

```bash
cp .env.example .env
```

Then fill in `.env`:

```env
GITHUB_TOKEN=your_github_token_here
GITHUB_USERNAME=your_github_username_here
```

`.env` is git-ignored. Never commit your token. The app finds `.env` by searching upwards from wherever you run it, so you can run it from the repo root or from inside `src/`.

## Usage

```bash
dotnet run --project src/GitHubWrapped
```

Enter the year when asked. It must be a year that isn't in the future.

The stats are printed to the console, and the page is saved as `github_wrapped_<username>_<year>.html` in the folder you ran it from. Open it in any browser:

```bash
open github_wrapped_jonesjacklewis_2026.html     # macOS
```

Generated pages are git-ignored.

## How it works

1. **Fetch:** `GitHubClient` posts one GraphQL query (`GitHub/Query.graphql`) for the user's `contributionsCollection` between 1 January and 31 December of the chosen year. It asks for:
   - the **contribution calendar**: a count and a shade (`contributionLevel`) for every day of the year
   - **repositories created** that year
   - **commits per repository**, each with the repo's primary language
2. **Deserialise:** the response maps onto the classes in `GitHub/Models.cs`. GraphQL errors (which GitHub returns as `200 OK` with an `errors` list) are turned into exceptions with GitHub's own message.
3. **Calculate:** `StatCalculator` flattens the calendar into one list of days and works out each stat with LINQ. The longest streak is a single pass over the days in date order.
4. **Render:** `HtmlReport` builds the page with C# raw string literals. The heatmap is a CSS grid with `grid-auto-flow: column`, so the days fill each week's column from Sunday to Saturday. The first column is padded with blank cells when 1 January isn't a Sunday. GitHub's own `contributionLevel` (`NONE` to `FOURTH_QUARTILE`) picks each square's shade, so it matches your profile exactly. Text is HTML-escaped, and numbers and dates use the invariant culture so the CSS works whatever your machine's locale is.

## Project structure

```text
github-wrapped/
├── src/GitHubWrapped/
│   ├── Program.cs              # reads .env, asks for the year, prints the report
│   ├── GitHub/
│   │   ├── GitHubClient.cs     # GraphQL request and error handling
│   │   ├── Models.cs           # response classes
│   │   └── Query.graphql       # the query (copied next to the built app)
│   ├── Stats/
│   │   └── StatCalculator.cs   # all the stats
│   └── Report/
│       └── HtmlReport.cs       # the shareable HTML page
└── tests/GitHubWrapped.Tests/
    ├── StatCalculatorTests.cs
    └── TestData/2026.json      # a saved real API response
```

## Running the tests

```bash
dotnet test
```

Run it from the repo root (where `GitHubWrapped.sln` is). Running it inside `src/` only builds the app.

## Built with

- C# / .NET 10
- [GitHub GraphQL API](https://docs.github.com/en/graphql)
- [DotNetEnv](https://github.com/tonerdo/dotnet-env) for loading `.env`
- [xUnit](https://xunit.net/) for tests

## Licence

MIT. See [LICENSE](LICENSE).
