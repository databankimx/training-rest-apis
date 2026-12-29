# The FastAPI Host

FastAPI is a Python host. You declare each route with a decorator above a function, and FastAPI sends each request to the right function. It can also build the description from your routes and models, so this chapter shows how that works, and how the host limits the description to the finished routes.

Before you start, read The Shared Contract. It defines the routes, the quote, the response envelope, the status codes, and the order of the checks that every host must match. This chapter covers only what this framework does differently.

The chapter follows the same six steps as the others: Ping and Test, reading one quote, creating a quote, the errors on create, the description with its Swagger page, and deployment. It ends with its own homework and summary.
