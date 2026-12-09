using System.Text.Json;
using LoanCalculator;

var body = "{\"RequestId\":\"123ABC\",\"Amount\":10000,";
try
{
    JsonSerializer.Deserialize<LoanRequest>(body);
}
catch (JsonException error)
{
    Console.WriteLine("400 Bad Request: " + error.Message);
}
