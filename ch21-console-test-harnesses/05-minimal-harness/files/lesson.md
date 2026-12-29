# Complete Files for Minimal API Console Harness

~~~paths
@all
Copy the files below into your project. Each file is complete, so it replaces the copy you have from an earlier lesson.

### `Harness.csproj`

```csharp
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

### `Program.cs`

```csharp
// The console harness for the ASP.NET Core Minimal API host. It sends the requests, checks each answer, and prints a PASS or a FAIL for each check.
// Start the host first, from the Minimal API host project with dotnet run. Then run this project from a second terminal with dotnet run.
using System.Net.Http;
using System.Text;
using System.Text.Json;

var baseUrl = Environment.GetEnvironmentVariable("BASE_URL") ?? "http://127.0.0.1:5000";
var client = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(5) };
const string Seed = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
const string Missing = "00000000-0000-4000-8000-0000000000ff";

// Sends one request and returns its status, its text, and its Location header.
async Task<(int Status, string Text, Uri? Location)> Send(HttpMethod method, string path, string? body = null, string contentType = "application/json")
{
    var request = new HttpRequestMessage(method, path);
    if (body is not null)
    {
        request.Content = new StringContent(body, Encoding.UTF8, contentType);
    }
    var response = await client.SendAsync(request);
    return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers.Location);
}

// Each check returns null when it passes, and a message saying what was wrong when it fails.
string? ExpectStatus(int actual, int wanted) => actual == wanted ? null : $"expected {wanted}, got {actual}";

async Task<string?> CheckPing()
{
    var (status, text, _) = await Send(HttpMethod.Get, "/ping");
    return ExpectStatus(status, 200) ?? (text.Contains("Loan Calculator is online") ? null : "the text does not say the server is online");
}

async Task<string?> CheckTestEchoes()
{
    var (status, text, _) = await Send(HttpMethod.Post, "/test", "{\"RequestId\":\"harness-test\"}");
    if (status != 200) return ExpectStatus(status, 200);
    using var document = JsonDocument.Parse(text);
    return document.RootElement.GetProperty("RequestId").GetString() == "harness-test" ? null : "RequestId was not echoed";
}

async Task<string?> CheckTestByUrl()
{
    var (status, text, _) = await Send(HttpMethod.Get, "/test/harness-test");
    if (status != 200) return ExpectStatus(status, 200);
    using var document = JsonDocument.Parse(text);
    return document.RootElement.GetProperty("RequestId").GetString() == "harness-test" ? null : "RequestId was not echoed";
}

async Task<string?> CheckTestRejectsText() => ExpectStatus((await Send(HttpMethod.Post, "/test", "RequestId=x", "text/plain")).Status, 415);

async Task<string?> CheckTestRejectsBadJson() => ExpectStatus((await Send(HttpMethod.Post, "/test", "{\"RequestId\": ")).Status, 400);

async Task<string?> CheckReadOneSeed()
{
    var (status, text, _) = await Send(HttpMethod.Get, $"/loan-quotes/{Seed}");
    if (status != 200) return ExpectStatus(status, 200);
    using var document = JsonDocument.Parse(text);
    return document.RootElement.GetProperty("TotalPaid").GetDecimal() == 10327.92m ? null : "TotalPaid was not 10327.92";
}

async Task<string?> CheckReadOneMissing() => ExpectStatus((await Send(HttpMethod.Get, $"/loan-quotes/{Missing}")).Status, 404);

async Task<string?> CheckCreateGoodBody()
{
    var (status, _, location) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"harness-create\",\"Amount\":10000,\"AnnualRate\":0.06,\"TermMonths\":12}");
    if (status != 201) return ExpectStatus(status, 201);
    return location is not null && location.ToString().StartsWith("/loan-quotes/") ? null : "the Location header was missing";
}

async Task<string?> CheckCreateRejectsText() => ExpectStatus((await Send(HttpMethod.Post, "/loan-quotes", "RequestId=x", "text/plain")).Status, 415);

async Task<string?> CheckCreateRejectsTextAmount()
{
    var (status, text, _) = await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"harness-create\",\"Amount\":\"ten thousand\",\"AnnualRate\":0.06,\"TermMonths\":12}");
    if (status != 400) return ExpectStatus(status, 400);
    return text.Contains("Amount must be a number.") ? null : "the message for Amount was missing";
}

async Task<string?> CheckCreateRejectsRule() => ExpectStatus((await Send(HttpMethod.Post, "/loan-quotes", "{\"RequestId\":\"harness-create\",\"Amount\":-1,\"AnnualRate\":0.06,\"TermMonths\":12}")).Status, 400);

async Task<string?> CheckDescription()
{
    var (status, text, _) = await Send(HttpMethod.Get, "/openapi.json");
    if (status != 200) return ExpectStatus(status, 200);
    using var document = JsonDocument.Parse(text);
    return document.RootElement.GetProperty("info").GetProperty("title").GetString() == "Loan Calculator" ? null : "the title was not Loan Calculator";
}

var checks = new List<(string Name, Func<Task<string?>> Run)>
{
    ("ping answers with the online text", CheckPing),
    ("test echoes the RequestId", CheckTestEchoes),
    ("test by URL echoes the RequestId", CheckTestByUrl),
    ("test answers 415 for text", CheckTestRejectsText),
    ("test answers 400 for bad JSON", CheckTestRejectsBadJson),
    ("read one answers the seed quote with its total", CheckReadOneSeed),
    ("read one answers 404 for a missing Id", CheckReadOneMissing),
    ("create answers 201 with a Location header", CheckCreateGoodBody),
    ("create answers 415 for text", CheckCreateRejectsText),
    ("create answers 400 for an amount that is text", CheckCreateRejectsTextAmount),
    ("create answers 400 for a loan rule", CheckCreateRejectsRule),
    ("the description is served at /openapi.json", CheckDescription),
};

int failed = 0;
foreach (var (name, run) in checks)
{
    string? problem;
    try
    {
        problem = await run();
    }
    catch (HttpRequestException error)
    {
        problem = $"could not reach the host ({error.Message})";
    }
    if (problem is null)
    {
        Console.WriteLine($"PASS  {name}");
    }
    else
    {
        failed++;
        Console.WriteLine($"FAIL  {name}: {problem}");
    }
}
Console.WriteLine($"{checks.Count - failed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;
```

~~~
