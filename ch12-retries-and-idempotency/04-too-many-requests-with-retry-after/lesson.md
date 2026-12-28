# Too Many Requests, with Retry-After

~~~paths
@all
A server that accepts every create without limit can be flooded, and retries make that worse. A client that gets no answer may retry again at once, and again. A limit says how many creates one client may make in a set time. When a client goes over that limit, the server answers `429 Too Many Requests`, and it sends `Retry-After`, the number of seconds the client should wait before it tries again.

The limit works in windows. Each client may make 20 creates in each 60-second window by default. The window starts with the client's first create. When the 60 seconds are over, the count starts again from zero. This is a fixed window, the simplest kind of limit.

A client is named by its `X-Client-Id` header. A client that sends no header is counted as `anonymous`, which means every client that sends no header shares one count. Naming the client keeps one busy client from using up the limit for everyone else. This is a teaching choice. Real servers usually name a client by its sign-in or its API key.

The server reads the limit from the `CREATE_LIMIT` environment variable when it starts. Set it to a larger number to try more creates, or to a smaller number to see the limit sooner.

A replayed create doesn't count. The server checks for a saved answer before it checks the limit, so a retry of an answer that was already saved gets its `201 Created` back even when the window is full. That keeps a retry from hitting the limit it was meant to respect.

@csharp
The controller counts each create under a lock, because two requests can arrive at the same time:

```csharp
lock (CreateLock)
{
    DateTime now = DateTime.UtcNow;
    var (count, started) = CreateCounts.TryGetValue(client, out var state) ? state : (0, now);
    // ...the window is reset here when it has ended...
    if (count >= CreateLimit)
    {
        full = true;
        waitSeconds = (int)Math.Ceiling((started + CreateWindow - now).TotalSeconds);
    }
}
```

* `Retry-After` is set on the response before the `429` answer is returned.
* The limit comes from `CREATE_LIMIT`, and it falls back to 20 when that variable isn't set.

@python
The create route counts each client's creates in its window:

```python
count, started = CREATE_COUNTS.get(client, (0, now))
if count >= CREATE_LIMIT:
    response = rejected(429, request_id, ["Too many quotes were created in a short time. Wait, then try again."])
    response.headers["Retry-After"] = str(math.ceil(started + CREATE_WINDOW_SECONDS - now))
    return response
```

* `math.ceil` rounds the wait up, so the client never comes back too early.
* `os.environ.get("CREATE_LIMIT", "20")` reads the limit, and it falls back to 20.

@javascript
The create route counts each client's creates in its window:

```javascript
let windowState = CREATE_COUNTS.get(client);
if (windowState.count >= CREATE_LIMIT) {
  res.set("Retry-After", String(Math.ceil((windowState.started + CREATE_WINDOW_MS - now) / 1000)));
  return rejected(res, 429, requestId, ["Too many quotes were created in a short time. Wait, then try again."]);
}
```

* `Math.ceil` rounds the wait up, so the client never comes back too early.
* `Number(process.env.CREATE_LIMIT ?? 20)` reads the limit, and it falls back to 20.

~~~

~~~paths
@all
## Try it

Start the server from the runner for this lesson. Send creates with one client name, `demo-client`. The first twenty answer `201`, and the twenty-first answers `429`:

```pwsh
1..21 | ForEach-Object { curl.exe -s -o NUL -w "%{http_code}`n" -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "X-Client-Id: demo-client" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}' }
```

Now look at the answer that was refused. Its status is `HTTP/1.1 429 Too Many Requests`, and its headers include a `Retry-After` with a number of seconds:

```pwsh
curl.exe -i -X POST http://localhost:5000/loan-quotes -H "Content-Type: application/json" -H "X-Client-Id: demo-client" -d '{"Amount":10000,"AnnualRate":0.06,"TermMonths":12}'
```

If you run the loop twice within one minute, the second run starts with a full window. Wait for the number of seconds in `Retry-After`, then try again.

## Check it automatically

The check file has fifty-two tests. Three are new.

* The fiftieth checks that the twenty-first create from one client gets `429` with `Retry-After`.
* The fifty-first checks that another client can still create while the first is limited.
* The fifty-second checks that a replayed create doesn't use up the limit.

The other forty-nine are the checks from A Reused Key with a Different Body and the chapter before it. Each check names its own client, so the checks never share a window, and they add quotes when they need them.

@csharp
Run the check from the solution folder in a second PowerShell 7 window:

```pwsh
dotnet test ReferenceServer.Tests
```

Expect a line that starts with `Passed!` and says `Passed: 52`.

@python
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
python -m pytest tests\test.py -v
```

Expect a line that says `52 passed`.

@javascript
With the server running, run the check from the project folder in a second PowerShell 7 window:

```pwsh
node --test tests/test.js
```

Expect a line that says `# pass 52`.

~~~
