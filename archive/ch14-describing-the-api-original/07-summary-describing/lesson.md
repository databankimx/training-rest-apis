# Summary: Describing the API

## What the server does now

* The description is served at `/openapi.json`, from `openapi.yaml` in Express, and from the code in FastAPI and ASP.NET Core.
* A Swagger UI page at `/docs` shows the description, and a caller can try requests from it.
* The read-one route documents `200` and `404`, and the create route documents its request example and its `201` answer.
* A check compares the documented codes and examples with the real answers.
* A changelog records the changes, with the version each one belongs to.

## The rules to remember

* A description is a promise, so document a status code only when the server gives it.
* An example must be one the server accepts or gives, and the check should send it.
* Generated descriptions only know what the code declares. Declare the status codes and shapes that matter.
* A check that fails loudly is worth more than a description nobody reads.
* A changelog is for people. Say whether each change needs anything from the caller.

## Check yourself

```quiz
What does the check in step 4 do to make sure a documented 404 is real?
◉ It sends a request for an unknown quote and expects a 404 back.
→ Right. A documented code is only trustworthy when the server gives it for a real request.
○ It reads the 404 description and checks the words are spelled correctly.
→ Spelling isn't the risk. A wrong status code is.
○ It deletes the 404 from the description so the server can't be wrong.
→ That hides the problem instead of checking it.
○ It counts the number of routes in the description.
→ A count of routes says nothing about whether the codes are real.
```

```quiz
Why does the Python description lack a schema for the 200 answer until the route declares one?
○ FastAPI doesn't support schemas.
→ FastAPI does support them, but it needs the route to say what it returns.
○ The 200 answer is always documented as an empty object.
→ The description can't guess the shape of an answer the code builds by hand.
◉ FastAPI builds the description from declarations, and the code doesn't declare that shape.
→ Right. A generated description only knows what the code tells it.
○ The Swagger page hides schemas by default.
→ The page shows what the description contains. The gap is in the description.
```

```quiz
Why does the changelog use an Unreleased heading for changes that haven't shipped?
○ So the changelog can be deleted once the release is out.
→ The changelog stays. Its history is the point.
○ Because a reader can't read version numbers.
→ Version numbers are how readers find a release.
◉ So a planned change can still be revised, and readers know it isn't promised yet.
→ Right. Unreleased marks a change that might still move before it ships.
```
