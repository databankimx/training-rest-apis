# Three Team Scenarios

This step works through three teams. Each team has the same loan calculator to build, and each makes a different choice from the same table.

## Scenario 1: a C# team with an existing web application

The team already runs an ASP.NET Core web application with pages and controllers. It wants the loan calculator in the same project, served under `/api`.

* The choice is ASP.NET Core MVC, because the team already writes controllers, and the API can share the application's project and its hosting.
* Minimal API would also work, but it would add a second style of C# code to a team that already has one.

## Scenario 2: a Python team with no pages

The team writes Python services and has no web pages to serve. It wants a description and a docs page without extra work.

* The choice is FastAPI, because the description and docs page come with the framework, and the team runs its own server.
* Flask would also work, but the team would add flask-smorest to get the same description and page.

## Scenario 3: a team with calls that arrive in bursts

The team's calculator is used in short bursts, a few times a day, and the team does not want to keep a server running between bursts. It runs its services on AWS.

* The choice is AWS Lambda behind API Gateway, because the team pays per call and keeps no server running.
* The team must keep the calculation stateless. A quote store that holds state between calls would need a separate service, and the function would then depend on that service.

## What the scenarios share

In every scenario, the team keeps the same URLs, the same methods, the same status codes, and the same error shape. Only the host changed.
