# Too Many Requests, with Retry-After

~~~paths
@all
A retry can also make things worse. If a client's retries come quickly enough, they can swamp the server. Rate limits protect the server by refusing requests past a set rate, and a refused client needs to know when to try again.

The quote API allows 20 creates in any 60-second window. Past that, the server answers `429 Too Many Requests`, with a `Retry-After` header that gives the number of seconds to wait. A client that reads the header can wait exactly that long, and it doesn't have to guess.

The limit counts only creates that make a quote. A replay with a saved key creates nothing, so it isn't counted and isn't refused. That's why the replay check runs first.

The limit is kept in memory for the whole server, not per client. This is a teaching limit, and a real API would count per caller.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The limit is checked by one helper, which returns how long to wait:

```csharp
private static int SecondsUntilCreateAllowed()
{
    lock (CreateGate)
    {
        DateTime now = DateTime.UtcNow;
        CreateTimes.RemoveAll(time => now - time >= CreateWindow);
        if (CreateTimes.Count < CreateLimit)
        {
            return 0;
        }
        return Math.Max(1, (int)Math.Ceiling((CreateWindow - (now - CreateTimes[0])).TotalSeconds));
    }
}
```

* `CreateTimes` holds the time of each recent create. Old times fall out of the window.
* `lock` keeps two requests from changing the list at the same time.

The create route sends the 429 when the helper asks it to wait:

```csharp
int wait = SecondsUntilCreateAllowed();
if (wait > 0)
{
    Response.Headers["Retry-After"] = wait.ToString(CultureInfo.InvariantCulture);
    return Rejected(429, requestId, new List<string> { "Too many quotes were created recently. Wait for the Retry-After time, then try again." });
}
```

@python
The helper keeps the times of recent creates and says how long to wait:

```python
def seconds_until_create_allowed() -> int:
    now = time.monotonic()
    while CREATE_TIMES and now - CREATE_TIMES[0] >= CREATE_WINDOW_SECONDS:
        CREATE_TIMES.pop(0)
    if len(CREATE_TIMES) < CREATE_LIMIT:
        return 0
    return max(1, math.ceil(CREATE_WINDOW_SECONDS - (now - CREATE_TIMES[0])))
```

* `time.monotonic` doesn't jump when the computer's clock changes, so the window stays accurate.
* The create route sends the 429 and its header:

```python
wait = seconds_until_create_allowed()
if wait > 0:
    limited = rejected(429, request_id, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."])
    limited.headers["Retry-After"] = str(wait)
    return limited
```

@javascript
The helper does the same job:

```javascript
function secondsUntilCreateAllowed() {
  const now = Date.now();
  while (createTimes.length > 0 && now - createTimes[0] >= CREATE_WINDOW_MS) createTimes.shift();
  if (createTimes.length < CREATE_LIMIT) return 0;
  return Math.max(1, Math.ceil((CREATE_WINDOW_MS - (now - createTimes[0])) / 1000));
}
```

The create route sets the header before it sends the 429:

```javascript
const wait = secondsUntilCreateAllowed();
if (wait > 0) {
  res.set("Retry-After", String(wait));
  return rejected(res, 429, requestId, ["Too many quotes were created recently. Wait for the Retry-After time, then try again."]);
}
```

Send the request above, with no key this time. Each send counts toward the limit. The 21st send inside a minute answers `429 Too Many Requests` with a `Retry-After` header. The runner shows the header under the status line. Pressing Send 21 times is slow, so the automatic check does it in one run.
~~~
