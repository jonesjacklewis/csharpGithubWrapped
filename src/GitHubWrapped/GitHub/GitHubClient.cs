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

    public GitHubClient(string token, string username, int year)
    {
        Token = token;
        Username = username;
        StartDate = new DateTime(year, 1, 1);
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

    public void GetRepositories()
    {
        var body = LoadQuery();
        var response = http.PostAsync(ApiUrl,
        new StringContent(body, System.Text.Encoding.UTF8, "application/json")).Result;


        Console.WriteLine(body);

        Console.WriteLine(response.Content.ReadAsStringAsync().Result);

    }

}