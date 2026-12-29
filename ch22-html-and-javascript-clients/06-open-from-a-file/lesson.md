# Open the Page from a File

Until now the browser loaded the page from the host, at the host's own address. A learner can also double-click the file on disk. Then the page's address starts with `file:`, which is a different origin from the host, and the browser blocks the page's calls to the host by default.

An origin is the scheme, host and port of an address. Pages may call only their own origin unless the other origin says it allows the call. This rule is called the same-origin policy.

The host says it allows the call with CORS headers:

* `Access-Control-Allow-Origin` names the origins that may call the host. `*` allows any origin.
* `Access-Control-Allow-Methods` lists the methods the host accepts, such as `GET`, `POST` and `OPTIONS`.
* `Access-Control-Allow-Headers` lists the request headers the host accepts. The JSON body needs `Content-Type`.

A JSON `POST` from another origin first sends an `OPTIONS` request, called a preflight. The host must answer it with the headers above, or the browser sends no `POST` at all. Each host in this step answers `OPTIONS` with those headers.

Run opens this step's page from its file. The script adds a line that shows the page's protocol, `file:`, and the form from Show the Errors works the same way. Without the headers, the form would fail, and the browser's console would show a CORS error.

These headers allow any origin. That suits a training host on your own computer. A real API would name the origins it trusts.

The script in this step uses the host's full address, `http://localhost:5000`, for every call. A relative address such as `/loan-quotes` would be read from the file's folder, not from the host. The Location is a link. The page window stays on its own files, so clicking it moves the page window to the quote. To return to the form, press Run again.
