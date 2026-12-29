# A Ping Button

In this step your script adds a button to the page. When the learner presses it, the script calls `/ping` with `fetch` and shows the text the host sends back.

Three parts make this work:

* `document.createElement` makes a new element, such as a button or a paragraph, in memory.
* `document.body.append` puts those elements on the page.
* `fetch` sends a request to an address and returns the response. Its `text()` method waits for the body and returns it as text.

The `await` keyword waits for each step to finish before the next one runs. Without it, the script would read the response before it arrived.

The `/ping` address is on the same host as the page, so the browser needs no extra permission to call it.
