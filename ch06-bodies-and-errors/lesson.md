# Bodies and Errors

The status code tells a caller what kind of answer it got. The body tells it the details, and this chapter covers the shape those details take. Every answer from the API has the same outer shape, every request body has a content type the server can check, and every error looks the same whatever went wrong.

Earlier chapters left parts of this out. The resource examples in Chapters 3 to 5 showed only the quote, to keep the names in view. This chapter shows the full shape, so you can see what a real answer looks like from start to finish.

Errors stay as a plain list of strings in this tutorial. The lesson A Production Error Model shows how a production API could turn each error into an object, with a code and the field it applies to, and what that change would cost its callers.

As before, the examples aren't runnable. Each lesson shows the requests, the answers, and what the server keeps.

---
