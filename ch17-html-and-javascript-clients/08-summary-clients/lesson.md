# Summary: HTML and JavaScript Clients

## What the page does

* The host serves `index.html` at `/`, and its scripts under `/static`.
* The learner's script builds the page's controls and calls the API with `fetch`.
* `fetch` sends a request and returns a response. `response.json()` and `response.text()` read the body.
* Run starts the host, copies the script into the host's `static` folder, and opens the page in a window.

## Why a page from a file is different

* A page opened from a file has the origin `file:`, which is not the host's origin.
* The browser allows a page to call only its own origin, unless the other origin allows it.
* A relative address such as `/loan-quotes` is read from the file's folder. The full host address must be used instead.
* The host allows a call from another origin with CORS headers. A JSON `POST` first sends an `OPTIONS` request, which the host must answer with the same headers.

## The rules to remember

* A page's address decides what its relative links and scripts point to.
* Serve the page from the host when you can. It needs no CORS rules.
* CORS headers that allow every origin suit a training host on your own computer. A real API should name the origins it trusts.
* Keep the page's controls in the script when the page is shared, so the HTML does not change between steps.

## Check yourself

```quiz
Why does the script in the file-opened page use http://localhost:5000 for each call?
○ Because the browser cannot read relative addresses at all.
→ The browser can read them. They just point to the wrong place for a page opened from a file.
○ Because the host refuses requests without a port number.
→ The host accepts requests with or without the port in its own address.
◉ Because a relative address is read from the file's folder, not from the host.
→ Right. A page opened from a file has no host of its own to read from.
○ Because the Location header always contains the full address.
→ The Location header is often a path. The script has to build the full address itself.
```

```quiz
Which CORS header lists the request headers the host accepts?
○ Access-Control-Allow-Origin
→ That header names the origins that may call the host.
◉ Access-Control-Allow-Headers
→ Right. The JSON body needs Content-Type, and this header lists it.
○ Access-Control-Allow-Methods
→ That header lists the methods, such as GET and POST, not the headers.
○ Content-Type
→ That is a request header the script sends. It is not a CORS header.
```

```quiz
What does the browser send before a JSON POST from a page opened from a file?
◉ An OPTIONS request, called a preflight, to ask whether the host accepts the call.
→ Right. The host must answer it with the CORS headers, or the POST is never sent.
○ A GET request for the host's home page.
→ The browser does not ask for the home page before a POST.
○ A second copy of the POST, to make sure it arrives.
→ The browser sends the POST only after the preflight is allowed.
○ A request to the file's folder on the disk.
→ The request goes to the host, not to the disk.
```
