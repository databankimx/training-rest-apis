# When Each Host Fits

Each host fits a team when certain conditions hold. The conditions below describe the situations where each host is a reasonable choice. They are not rankings.

* **ASP.NET Core MVC** fits a team that already builds C# web applications with controllers and views, and wants the API in the same project as its pages.
* **ASP.NET Core Minimal API** fits a team that writes C# services and wants the smallest set of parts for an API with no pages.
* **FastAPI** fits a team that writes Python, wants typed parameters and a description built in, and runs its own server.
* **Flask** fits a team that writes Python and wants a small core, with flask-smorest to add the description and the page.
* **Express** fits a team that writes JavaScript on a server, and wants a small framework with a large set of middleware.
* **AWS Lambda behind API Gateway** fits a team that runs on AWS, has calls that are spread out over time, and can keep no state in the function.
* **Azure Functions with HTTP triggers** fits a team that runs on Azure, has the same spread-out calls, and can keep no state in the function.

## Questions to ask before choosing

* What language does the team already write well?
* Will the service need memory that lasts between calls? If it will, a function is a poor fit, unless the state lives in a separate service.
* Does the team run servers, or would it rather pay per call?
* Does the API need a page that people read, or is an OpenAPI file enough?

A team that answers these questions in order will usually narrow the choice to two or three hosts. The skills of the team then decide between them.
