# 1. Build the Ping and Test Server, Then Read the HTTP

This chapter builds the first two endpoints of the loan calculator, Ping and Test. You'll write the server one piece at a time in the language you're following, and then you'll send it requests and read what comes back.

The steps are short on purpose. Each one adds one idea, shows the complete file as it stands, and explains the design choice in it. You'll create your own project for the server, outside the course folder, and build it there. The finished version is in `ch01-http-in-one-page\samples`, and you can compare your files with it.

Once the server runs, the rest of the chapter explains HTTP, the text protocol that carries each request and response, using the exchanges you've just made. HTTP is the protocol that web browsers, phones, and servers use to talk to each other. You don't need to know all of it to build an API. You do need to recognize its parts, because when something goes wrong, the answer is usually sitting in one of them.

This chapter is short on purpose. It covers the parts you'll meet in the loan calculator, and nothing more. Chapter 4 covers methods in full, and Chapter 5 covers status codes in full.

You'll send real requests in this chapter, so have PowerShell 7 (`pwsh`) ready. Each step shows the commands.

**Libraries.** This chapter uses no packages beyond the web framework for your language: ASP.NET Core in C#, FastAPI and uvicorn in Python, and Express in JavaScript.
