# The Order of Decisions

A designer meets the decisions in a fixed order. Each one depends on the decisions before it, so the order matters.

| Order | Decision | Taught in |
|---|---|---|
| 1 | What a request and a response are, and what goes in each | Ping, Test, and HTTP |
| 2 | Resource style or action style, for each part of the service | Two Designs, One Calculation |
| 3 | The names and URLs of the resources | Naming Resources |
| 4 | The method for each operation | Methods |
| 5 | The status code for each outcome | Status Codes |
| 6 | The body shapes and one consistent error response | Bodies and Errors |
| 7 | Where the resources are kept while the service runs | Storing Resources in Memory |
| 8 | Which operations are actions, with no stored state | Action Endpoints |
| 9 | How a large collection is paged and sorted | Collections: Paging and Sorting |
| 10 | Which fields a caller can filter on, and which fields a response can leave out | Filtering and Partial Responses |
| 11 | How responses are cached, and when a 304 saves work | Caching and Conditional Requests |
| 12 | How a retried request avoids a duplicate | Retries and Idempotency |
| 13 | How the API changes without breaking callers | Versioning and Change |
| 14 | How the API is described, and how the description is checked | Describing the API |
| 16 | Which host runs the API, and how its routing, validation and errors work | The Express Host through The ASP.NET Core Minimal API Host |
| 21 | How the API is tested without a browser | Console Test Harnesses |
| 22 | How a client calls the API | HTML and JavaScript Clients |
| 23 | How a finished application is organized | Completed Applications |
| 24 | Whether a serverless function fits, and how it is tested | Serverless: AWS Lambda Behind API Gateway |
| 25 | How an Azure function with an HTTP trigger fits the same rule | Serverless: Azure Functions with HTTP Triggers |
| 26 | Which host fits the team | Choosing a Platform |

Some decisions are made once for the whole API, such as the URLs and the error shape. Others are made for each part, such as whether one operation is an action. Decide the once-only decisions first, because the later ones depend on them.
