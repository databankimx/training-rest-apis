# The Link to the Next Page

~~~paths
@all
A caller that gets page 2 still has to work out the address of page 3. It can, from the page and page size it sent, but every caller would have to do that arithmetic and get it right. The server does it for them.

The answer for each page names the next one. The body has a `Next` field with the address, and the same address goes in a `Link` header, which is the standard place for it. On the last page there's no next page, so `Next` is `null` and there's no `Link` header at all.

The last page is found from the total. With 25 quotes and a page size of 10, the last page is page 3. The arithmetic is the total divided by the page size, rounded up, so a partial page still counts.

The complete files for this step are in the Complete files lesson after this one.

@csharp
The last page is the total divided by the size, rounded up, and never less than 1:

```csharp
int lastPage = Math.Max(1, (quotes.Count + size - 1) / size);
```

The next address is set only when there's a page after this one:

```csharp
string? next = pageNumber < lastPage ? $"/loan-quotes?page={pageNumber + 1}&pageSize={size}" : null;
if (next is not null)
{
    Response.Headers.Append("Link", $"<{next}>; rel=\"next\"");
}
```

* The `Link` header is only added when there is a next page.
* The body's `Next` field is `null` on the last page.

@python
The last page is the total divided by the size, rounded up, and never less than 1:

```python
last_page = max(1, (len(quotes) + page_size - 1) // page_size)
```

The next address is set only when there's a page after this one:

```python
next_link = f"/loan-quotes?page={page + 1}&pageSize={page_size}" if page < last_page else None
headers = {"Link": f'<{next_link}>; rel="next"'} if next_link else {}
```

* The `headers` dictionary is empty on the last page, so no `Link` header is sent.
* The body's `Next` field is `None` on the last page, which becomes `null` in JSON.

@javascript
The last page is the total divided by the size, rounded up, and never less than 1:

```javascript
const lastPage = Math.max(1, Math.ceil(quotes.length / size.value));
```

The next address is set only when there's a page after this one:

```javascript
const next = page.value < lastPage ? `/loan-quotes?page=${page.value + 1}&pageSize=${size.value}` : null;
if (next !== null) res.set("Link", `<${next}>; rel="next"`);
```

* The `Link` header is only set when there is a next page.
* The body's `Next` field is `null` on the last page.

Send `GET /loan-quotes?page=2&pageSize=10`. The body's `Next` is `/loan-quotes?page=3&pageSize=10`, and the `Link` header says the same thing. Then send `GET /loan-quotes?page=3&pageSize=10`. It holds five quotes, and `Next` is `null`.
~~~
