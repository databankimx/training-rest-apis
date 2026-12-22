# The Order of Decisions

A designer meets the decisions in a fixed order. Each one depends on the decisions before it, so the order matters.

| Order | Decision | Taught in |
|---|---|---|
| 1 | What a request and a response are, and what goes in each | Chapter 1 |
| 2 | Resource style or action style, for each part of the service | Chapter 2 |
| 3 | The names and URLs of the resources | Chapter 3 |
| 4 | The method for each operation | Chapter 4 |
| 5 | The status code for each outcome | Chapter 5 |
| 6 | The body shapes and one consistent error response | Chapter 6 |
| 7 | Where the resources are kept while the service runs | Chapter 7 |
| 8 | Which operations are actions, with no stored state | Chapter 8 |
| 9 | How a large collection is paged and sorted | Chapter 9 |
| 10 | Which fields a caller can filter on, and which fields a response can leave out | Chapter 10 |
| 11 | How responses are cached, and when a 304 saves work | Chapter 11 |
| 12 | How a retried request avoids a duplicate | Chapter 12 |
| 13 | How the API changes without breaking callers | Chapter 13 |
| 14 | How the API is described, and how the description is checked | Chapter 14 |
| 15 | Which host runs the API, and how its routing, validation and errors work | Chapter 15 |
| 16 | How the API is tested without a browser | Chapter 16 |
| 17 | How a client calls the API | Chapter 17 |
| 18 | How a finished application is organized | Chapter 18 |
| 19 | Whether a serverless function fits, and how it is tested | Chapter 19 |
| 20 | How an Azure function with an HTTP trigger fits the same rule | Chapter 20 |
| 21 | Which host fits the team | Chapter 21 |

Some decisions are made once for the whole API, such as the URLs and the error shape. Others are made for each part, such as whether one operation is an action. Decide the once-only decisions first, because the later ones depend on them.
