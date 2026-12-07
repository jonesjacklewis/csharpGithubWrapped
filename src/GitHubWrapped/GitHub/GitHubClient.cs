using System;
using System.IO;
using System.Text.Json;

namespace GitHubWrapped.GitHub;

public class GitHubClient
{
    private string Token { get; }
    private string Username { get; }
    private DateTime StartDate { get; }
    private DateTime EndDate { get; }
    private string ApiUrl { get; } = "https://api.github.com/graphql";
    private readonly HttpClient http = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);


    public GitHubClient(string username, string token, int year)
    {
        Username = username;
        Token = token;
        StartDate = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        EndDate = StartDate.AddYears(1).AddSeconds(-1);

        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("GitHubWrappedApp");
    }

    private string LoadQuery()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "GitHub", "Query.graphql");
        var query = File.ReadAllText(path);
        return JsonSerializer.Serialize(new
        {
            query,
            variables = new { username = Username, from = StartDate.ToString("o"), to = EndDate.ToString("o") }
        });
    }

    public async Task<ContributionsCollection> GetRepositories()
    {
        var body = LoadQuery();
        var response = await http.PostAsync(ApiUrl, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        if(!response.IsSuccessStatusCode)
            throw new Exception($"GitHub returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        var result = await response.Content.ReadAsStringAsync();

        var apiResponse = JsonSerializer.Deserialize<ApiResponse>(result, JsonOptions);

        if (apiResponse?.Errors is { Count: > 0 })
            throw new Exception(apiResponse.Errors[0].Message);

        return apiResponse?.Data?.User.ContributionsCollection ?? throw new Exception("No data returned");
    }

}