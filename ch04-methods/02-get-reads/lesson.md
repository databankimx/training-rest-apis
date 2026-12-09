# GET Reads

`GET` asks for a representation of the resource and changes nothing. It has no body, because the address says everything the server needs.

The calculator uses `GET` in three places:

```
GET /ping HTTP/1.1
GET /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44 HTTP/1.1
GET /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44/schedule HTTP/1.1
```

A `GET` for an address that doesn't exist answers `404 Not Found`. A `GET` for a quote that does exist answers `200 OK` with the quote in the body.

Because a `GET` changes nothing, a client can send it as often as it likes. That's the property called safe, and the next-but-one step explains it.
