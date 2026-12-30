# The Methods We Use

Look at this request and try to tell what it does:

```
POST /test HTTP/1.1
```

The path is `/test`, which names the Test endpoint. That's the thing being used. But the path doesn't say whether the request reads, changes, or removes anything. That job belongs to the first word of the start line, the method.

The method says what you want done. The path says what it's done to. Once you see that split, you can read any request in this tutorial.

This lesson uses two methods, `GET` and `POST`. Each one is a verb.

`GET` reads something back, and it changes nothing. This request asks for the status of the API:

```
GET /ping HTTP/1.1
Host: localhost:5000
```

A `GET` has no body. The blank line after the headers is the end of the request.

`POST` sends something to the server to be handled. This request sends a request object to the Test endpoint and gets an answer back:

```
POST /test HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{"RequestId":"123ABC"}
```

A `POST` carries a body, because the body is what the server works on.

The same path can take different methods. In Create, Read, Update, and Delete, the quotes path takes both of these:

* `GET /loan-quotes` reads the list of quotes.
* `POST /loan-quotes` creates a new quote.

The path is the same in both lines. Only the method changes, and the method changes the action.

That lesson also introduces `PUT` and `DELETE`, which replace and remove a quote. Each method has its own rules about what it may change and whether it's safe to repeat. Those rules come later, so for now, the only idea to keep is the split: the method is the verb, and the path is the noun.
