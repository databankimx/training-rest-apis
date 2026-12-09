# Storage

The resource design keeps its quotes in an in-memory dictionary, keyed by `Id`. The dictionary holds the quotes as long as the program runs, and it loses them when the program stops. Every platform in the resource design works this way, so a learner who restarts the program and finds the quotes gone is seeing the design work as intended, not a bug.

The action design stores nothing. Each call carries everything the API needs to answer it, so there's nothing to lose.

## Why the serverless chapters use only the action design

On AWS Lambda and Azure Functions, each request may run in a new environment, and that environment can disappear between requests. A dictionary in memory would hold a quote in one environment and never see it from another. So the serverless chapters, 16 and 17, use only the action design. That's not a limitation of the tutorial. It's the design that fits how serverless platforms run code.

## What the dictionary means on each platform

On each platform, the dictionary lives inside the process that runs the API. Two copies of the API running at once each have their own dictionary, so a quote created on one copy won't appear on the other. That's another reason the tutorial doesn't pretend the dictionary is a database.
