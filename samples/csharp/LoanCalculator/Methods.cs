namespace LoanCalculator;

// The HTTP methods and their safe and idempotent rules (Chapter 4).
public static class Methods
{
    private static readonly Dictionary<string, (bool Safe, bool Idempotent)> Rules = new()
    {
        ["GET"] = (true, true),
        ["POST"] = (false, false),
        ["PUT"] = (false, true),
        ["PATCH"] = (false, false),
        ["DELETE"] = (false, true),
    };

    public static string Describe(string method)
    {
        var (safe, idempotent) = Rules[method];
        var properties = new List<string>();
        if (safe) properties.Add("safe");
        if (idempotent) properties.Add("idempotent");
        string text = properties.Count > 0 ? string.Join(", ", properties) : "neither safe nor idempotent";
        return $"{method}: {text}";
    }
}
