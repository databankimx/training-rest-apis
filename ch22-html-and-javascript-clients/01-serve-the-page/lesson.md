# Serve the Page

A web page is a file that the browser reads, plus the scripts it loads. The host sends that file when the browser asks for `/`, and sends the script when the page asks for `/static/main.js`.

Each host in this step has two additions:

* A `static` folder with `index.html` in it. The page loads one script, `/static/main.js`.
* A few lines of code that send `index.html` at `/` and the files in `static` under `/static`.

Choose a host in the list beside Run, and press Run. The host starts, your `main.js` is copied into its `static` folder, and the page opens. The page shows the line that your script writes.

Your code is `main.js`. In this step it changes one line of text on the page. The script runs in the page, so it can read and change what the page shows, but it can't use the file system.
