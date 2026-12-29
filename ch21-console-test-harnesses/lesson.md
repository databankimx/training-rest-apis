# Console Test Harnesses

Chapters 16 to 20 built the same contract on five hosts. This chapter checks each one. A harness is a small console program that sends the API's requests, reads each answer, and prints a PASS or a FAIL for every check. It runs in a terminal, with no browser, so it can run again after each change.

Each host gets its own harness, in the host's language:

* Express, with Node.js and no packages.
* FastAPI, with Python and the standard library.
* Flask, with Python and the standard library.
* ASP.NET Core MVC, with a C# console project.
* ASP.NET Core Minimal APIs, with a C# console project.

The checks are the same in every language. Each one covers a part of the contract from Chapters 16 to 20: the ping and test routes, reading one quote, creating a quote, the answers for a bad body and a rule-breaking loan, and the description. A harness that passes on one host should pass on every host, which is the point of having one contract.

Start the host first, in its project from the host's own chapter, on port 5000. Then run the harness from a second terminal. The harness reads `BASE_URL` if you set it, so you can point it at another address. Without it, the harness uses `http://localhost:5000`.

Each harness exits with 0 when every check passes, and with 1 when any check fails. A continuous integration pipeline can run the harness and fail the build on a 1.
