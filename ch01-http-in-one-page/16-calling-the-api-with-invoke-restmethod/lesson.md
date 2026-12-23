~~~paths
@all
# Calling the API with Invoke-RestMethod

`curl.exe` shows you the raw exchange, but code that calls the API usually wants the values as named fields, not as text. PowerShell's `Invoke-RestMethod` does that. It sends the request, reads the JSON response, and gives you an object whose properties match the response fields.

The Test endpoint answers with a `RequestId`, a `Success` flag, and an `Errors` array. `Invoke-RestMethod` turns that body into an object, so you can read `RequestId` as a property.

There's a trade-off. `Invoke-RestMethod` hides the start line and the headers, and it treats a `4xx` or `5xx` status as an error. You can catch that error and read the body the server sent. When you need the status or a header, go back to `curl.exe -i`.

@csharp
## Run it

Click **Start server** in the lesson runner, or run `dotnet run` in the `ReferenceServer` folder in PowerShell 7. Wait for the listening line.

@python
## Run it

Click **Start server** in the lesson runner, or run `python -m ch01_reference_server.app` in your project folder in PowerShell 7. Wait for the listening line.

@javascript
## Run it

Click **Start server** in the lesson runner, or run `node server.js` in your project folder in PowerShell 7. Wait for the listening line.

@all
From a second PowerShell 7 window, start with the ping endpoint:

```pwsh
Invoke-RestMethod -Uri http://localhost:5000/ping
```

The timestamp and `Loan Calculator is online` should print as one line of text. The ping response is plain text, so PowerShell returns a string, not an object.

Next, send a good request to the Test endpoint. Build the body as a hashtable, convert it to JSON, and read the fields from the response:

```pwsh
$body = @{ RequestId = "123ABC" } | ConvertTo-Json
$response = Invoke-RestMethod -Uri http://localhost:5000/test -Method Post -Body $body -ContentType "application/json"
$response.RequestId
$response.Success
```

The first line should print `123ABC`, and the second should print `True`.

Last, send a request without a `RequestId`. The server answers `400 Bad Request`, which `Invoke-RestMethod` treats as an error, so the request goes in a `try` block and the body is read from the error:

```pwsh
$body = @{ Amount = 10000 } | ConvertTo-Json
try {
    Invoke-RestMethod -Uri http://localhost:5000/test -Method Post -Body $body -ContentType "application/json"
}
catch {
    $_.ErrorDetails.Message
}
```

The output should be the server's JSON body, with `Success` set to `false` and `RequestId is required.` in its `Errors` list.

Stop the server with Ctrl+C before you move on.
~~~
