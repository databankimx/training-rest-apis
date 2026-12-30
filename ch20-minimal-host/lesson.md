# The ASP.NET Core Minimal API Host

Minimal APIs are the other way to write ASP.NET Core. There are no controller classes. Each route is one call to `MapGet` or `MapPost`, with the code for that route written beside it. Swashbuckle reads the metadata on each route and writes the description.

Before you start, read The Shared Contract. It defines the routes, the quote, the response envelope, the status codes, and the order of the checks that every host must match. This chapter covers only what this framework does differently.

The chapter follows the same six steps as the others: Ping and Test, reading one quote, creating a quote, the errors on create, the description with its Swagger page, and deployment. It ends with its own homework and summary.
