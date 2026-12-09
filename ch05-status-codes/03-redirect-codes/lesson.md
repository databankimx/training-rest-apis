# Redirect Codes

The calculator doesn't redirect, so it returns none of these. You'll need them in other APIs, and one of them matters in Chapter 11.

* `301 Moved Permanently` and `302 Found` tell the client that the address has changed. The client follows the `Location` header to the new one. A `301` is cached, so clients will keep using the new address.
* `304 Not Modified` says that the client's copy is still current. The client sends a conditional request, and the server answers `304` with no body, so the client reuses what it already has.

The `304` is the one to remember. Chapter 11 uses it to save bandwidth, and it depends on the safe property from Chapter 4.
