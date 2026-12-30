# Homework: HTML and JavaScript Clients

Each item is a design question. Write your answer first, then open the spoiler.

## Item 1: A page on a different server

A team wants the page on a content delivery network and the API on its own server. Which CORS header must name the page's origin, and why is the wildcard used in this chapter not a good choice for that team?

~~~spoiler
Access-Control-Allow-Origin must name the page's origin, such as https://pages.example.com, so the API answers only that page. The wildcard lets any site call the API, which suits a training host on your own computer, but a real API should name the origins it trusts.
~~~

## Item 2: Controls built by the script

A team builds every control in index.html, so the script only fetches data. What do you gain, and what do you give up, compared with building the controls in the script?

~~~spoiler
Putting the controls in index.html keeps the layout in one place, and a designer can change it without touching the script. The cost is that the shared page can no longer change from step to step, so this chapter builds the controls in the script, where each step can show its own.
~~~

## Item 3: Works from the host, fails from a file

A page loads its script from /static/main.js. It works when the host serves it, but fails when the page opens from a file. What changes, and what does the browser's console show that the page does not?

~~~spoiler
From a file, /static/main.js is read from the top of the disk, so the script never loads. The fix is a relative address for the file-opened copy, or a full address to the host. The console shows the address it tried and why it failed, such as a 404 for the script or a CORS error for a call to the API.
~~~
