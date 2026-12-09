# Methods as Verbs

The method is the verb in the request's start line, and it says what the client wants done to the resource at the address. The same address can take several methods, and each one means something different.

| Method | Meaning | Used by the calculator |
|---|---|---|
| `GET` | Read the resource | Yes |
| `POST` | Create a resource, or send a request for work | Yes |
| `PUT` | Replace the resource with the body | Yes |
| `PATCH` | Change part of the resource | No |
| `DELETE` | Remove the resource | Yes |

The calculator uses four of the five methods. The fifth, `PATCH`, is real, and you'll meet it in other APIs, so the next steps explain it as well.

The method sets the meaning, and the address sets the target. `DELETE /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44` removes that one quote, and `GET` on the same address reads it. You don't need a different address for each action.
