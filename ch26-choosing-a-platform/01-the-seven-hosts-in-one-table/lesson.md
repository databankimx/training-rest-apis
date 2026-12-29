# The Seven Hosts in One Table

The table compares the seven hosts in the terms the course has used since The Express Host. Each row is a design question a team has to answer for its service.

| Question | ASP.NET Core MVC | ASP.NET Core Minimal API | FastAPI | Flask | Express | AWS Lambda behind API Gateway | Azure Functions with HTTP triggers |
|---|---|---|---|---|---|---|---|
| Language | C# | C# | Python | Python | JavaScript | C#, Python or JavaScript | C#, Python or JavaScript |
| How a route is set | Attributes on controller actions | Calls such as `MapGet` and `MapPost` | Decorators on functions | Decorators on functions | Calls such as `app.get` and `app.post` | Set in API Gateway | Set in the function's trigger |
| How the body is read | Model binding from the request | Parameters or typed request objects | Typed parameters | Parsed by the function, with flask-smorest for the schema | Parsed by middleware, then read | Read from the event's body string | Read from the request object |
| Where validation lives | Attributes and checks in the action | Checks in the handler | Types and models | Schemas from flask-smorest, and checks | Checks in the handler | Checks in the handler | Checks in the function |
| Error shape | Set by the team's own response type | Set by the team's own response type | Set by the team, with the framework's defaults | Set by the team, with flask-smorest | Set by the team, in the handler | Set by the team, in the response body | Set by the team, in the response body |
| Description and page | Swagger UI, from Swashbuckle | Swagger UI, from the framework | Built in: the description and the docs page | flask-smorest: the description and the page | The description is published, with a Swagger UI page | The OpenAPI file, without a page | The description is built by the team |
| State | Memory while the process runs | Memory while the process runs | Memory while the process runs | Memory while the process runs | Memory while the process runs | None between calls | None between calls |
| Where it runs | A server the team runs | A server the team runs | A server the team runs | A server the team runs | A server the team runs | AWS, billed per call | Azure, billed per call |

Some cells are short because the course didn't cover that detail in the chapter that built the host. The description rows are covered in full in Describing the API, and in the chapter for each host.

Read the table by row, not by column. A row shows what a team must decide, and the cells show how each host answers it.
