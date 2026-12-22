using System;
using System.Collections.Generic;
using System.Text.Json;

// The answer the function returns: a status code, a content type and a JSON body, built by hand so you can see the shape.
var answer = new Dictionary<string, object?>
{
    ["RequestId"] = "lesson-1",
    ["Success"] = true,
    ["Errors"] = new List<string>(),
    ["MonthlyPayment"] = 860.66m,
};

Console.WriteLine("Status: 200");
Console.WriteLine("Content type: application/json");
Console.WriteLine("Body: " + JsonSerializer.Serialize(answer));
