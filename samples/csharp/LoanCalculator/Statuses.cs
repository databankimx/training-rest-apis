namespace LoanCalculator;

// The status codes from Chapter 5, with their names and the family each one belongs to.
public static class Statuses
{
    private static readonly Dictionary<int, string> Families = new()
    {
        [1] = "informational",
        [2] = "success",
        [3] = "redirect",
        [4] = "client error",
        [5] = "server error",
    };

    private static readonly Dictionary<int, string> Names = new()
    {
        [200] = "OK", [201] = "Created", [202] = "Accepted", [204] = "No Content",
        [301] = "Moved Permanently", [302] = "Found", [304] = "Not Modified",
        [400] = "Bad Request", [401] = "Unauthorized", [403] = "Forbidden", [404] = "Not Found",
        [405] = "Method Not Allowed", [409] = "Conflict", [415] = "Unsupported Media Type",
        [422] = "Unprocessable Content",
        [500] = "Internal Server Error", [502] = "Bad Gateway", [503] = "Service Unavailable", [504] = "Gateway Timeout",
    };

    public static string Family(int code) => Families[code / 100];

    public static string Describe(int code) => $"{code} {Names[code]}: {Family(code)}";
}
