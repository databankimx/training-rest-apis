# The ASP.NET Core MVC Host

ASP.NET Core MVC is the controller style of ASP.NET Core. You write a class that derives from `ControllerBase`, and each method with a route attribute answers one request. The description comes from Swashbuckle, and this host filters it in one place, so the page shows only the finished routes.

Before you start, read The Shared Contract. It defines the routes, the quote, the response envelope, the status codes, and the order of the checks that every host must match. This chapter covers only what this framework does differently.

The chapter follows the same six steps as the others: Ping and Test, reading one quote, creating a quote, the errors on create, the description with its Swagger page, and deployment. It ends with its own homework and summary.
