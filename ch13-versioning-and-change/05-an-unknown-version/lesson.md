# An Unknown Version

~~~paths
@all
Three things can go wrong with a version. The header can name a version the server doesn't have. The URL and the header can disagree. The URL can name a version the server doesn't have at all.

The first two are the caller's mistake, and the server answers `400 Bad Request` with a message that says what to fix. The third is a route that doesn't exist, so the server answers `404 Not Found`. That answer is not in the error envelope from earlier chapters, because no route ran to build one. A client should check the status code first and read the body second.

The URL wins when both are sent. A request to `/v2/` with `Api-Version: 1` is refused, because the two names disagree and the server won't guess which one the caller meant.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The check reads both the header and the path:

```csharp
string urlVersion = Request.Path.StartsWithSegments("/v2") ? "2" : Request.Path.StartsWithSegments("/v1") ? "1" : "";
if (urlVersion != "" && header != "" && header != urlVersion)
{
    return Rejected(400, null, new List<string> { "The version in the URL and the Api-Version header must match." });
}
```

* `StartsWithSegments` checks the start of the path, so `/v2` matches `/v2/loan-quotes`.

@python
The same check, after the header check:

```python
path = request.url.path
url_version = "2" if path.startswith("/v2/") else "1" if path.startswith("/v1/") else None
if url_version is not None and header is not None and header != url_version:
    return rejected(400, None, ["The version in the URL and the Api-Version header must match."])
```

* A path with no version returns `None`, so only the header is checked.

@javascript
The same check in JavaScript:

```javascript
const urlVersion = req.path.startsWith("/v2/") ? "2" : req.path.startsWith("/v1/") ? "1" : undefined;
if (urlVersion !== undefined && header !== undefined && header !== urlVersion) {
  rejected(res, 400, null, ["The version in the URL and the Api-Version header must match."]);
  return true;
}
```

* `undefined` means the URL doesn't name a version, the same as `None` in Python.

Send `GET /v2/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7` with `Api-Version: 1`. The answer is `400 Bad Request`, because the two versions disagree. Then send `GET /v3/loan-quotes/7c9e6679-7425-40de-944b-e07fc1f90ae7`. The answer is `404 Not Found`, because there is no version 3.
~~~
