# Methods

Chapter 3 gave every quote an address. This chapter is about the verb you send to that address. The method you choose tells the caller, and anyone who reads your API, what the call will do to the server.

The methods here are GET, POST, PUT, PATCH, and DELETE. Each one makes a promise about the server's state, and some of those promises are easy to break by accident. Breaking one can cost a caller a duplicate quote or a deleted record they didn't mean to remove.

As in Chapter 3, the examples aren't runnable. The reference server has no quote routes yet, so each lesson shows the route declarations in C#, Python, and JavaScript, then the requests, the answers, and what the server keeps. Every example uses the same quote as Chapter 3, unless a step says otherwise.

---
