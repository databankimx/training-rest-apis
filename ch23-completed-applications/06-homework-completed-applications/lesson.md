# Homework: Completed Applications

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: Two hosts, one page

Your team serves the same API from Express and from the MVC host. The page must call whichever host the learner picked. Which host should serve the page, and what must the other host allow for the page to call it?

~~~spoiler
Serve the page from one host, and let it call its own addresses. The other host can answer the page only if it sends CORS headers that name the page's origin. A page served from a second origin always needs those headers, so this is more work than serving one page from one host.
~~~

## Item 2: The harness in the host project

A team moves the harness into the host project, so the host and the checks build together. What does the team gain, and what does it give up?

~~~spoiler
The team gains one project to open and one build to run. It gives up the separation that keeps the host small. The host would then compile console code and test packages, and a change to the checks could break a deployment that only needs the API.
~~~

## Item 3: A different port without editing code

A learner wants the Flask host on port 8080. Which environment variable starts the host on that port, and what happens to the tests and the harness if only the host changes?

~~~spoiler
Setting PORT to 8080 before starting the host moves it, and the host reads that value without any code change. The harness reads BASE_URL, so setting BASE_URL to http://localhost:8080 lets it check the new port. The Python tests read BASE_URL too, so set it for them as well. If you leave it unset, they check port 5000 and fail while the host is on 8080.
~~~
