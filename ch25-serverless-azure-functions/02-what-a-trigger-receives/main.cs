using System;
using System.Linq;
using System.Text.Json;

// The body the HTTP trigger hands the function, as text. A real HttpRequestData needs the host's context, so this sample starts from the body text the trigger would read.
string requestText = """{"RequestId":"lesson-1","Amount":10000,"AnnualRate":0.06,"TermMonths":12}""";
JsonElement body = JsonDocument.Parse(requestText).RootElement;

Console.WriteLine("Route: calculate-payment");
Console.WriteLine("Method: POST");
Console.WriteLine("Content type: application/json");
Console.WriteLine("Body fields: " + string.Join(", ", body.EnumerateObject().Select(p => p.Name)));
