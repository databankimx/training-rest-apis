# Summary: The ASP.NET Core MVC Host

## What you built

* A controller that answers Ping, Test, reading one quote, creating a quote, and the validation cases.
* A description from Swashbuckle, filtered in one place so the page shows only the finished routes, with examples added for each answer.
* A deployment step that reads the port from the environment and runs the app on the server.

## The rules to remember

* A route needs a route attribute that names its method and path.
* The filter in `DocInclusionPredicate` decides which routes the page shows, so add a finished route to it.
* A documented status code is a promise. When the host changes an answer, change the description too.

## Check yourself

```quiz
Where does the MVC host decide which routes the description shows?
○ On each route's attribute only.
→ The attribute names the route. It doesn't decide what the page shows.
○ In the list of examples on the Swagger page.
→ The examples come from the code. They don't choose the routes.
◉ In `DocInclusionPredicate`, in one place.
→ Right. The predicate keeps only the routes that are finished.
○ The page shows every route the app maps, without a filter.
→ This host filters the routes. Without the filter, unfinished routes would appear.
```

```quiz
What does a controller method need to answer a route?
◉ A route attribute, such as HttpGet, that names the method and the path.
→ Right. The attribute tells ASP.NET Core which requests the method answers.
○ A line in the Swagger page.
→ The page is built from the code, not the other way around.
○ A listing in a separate description file.
→ This host builds its description from the code.
○ A separate server for each route.
→ All routes run on the same host.
```

```quiz
What does a successful create answer under the contract?
○ 200 with an empty body.
→ A create makes a new quote, so the answer is 201.
○ 204 with no body.
→ 204 is used by the delete route, not by create.
○ 302 to the Swagger page.
→ A redirect is not the answer to a create.
◉ 201 with the quote and a Location header that names the new address.
→ Right. The Location header tells the client where the new quote lives.
```
