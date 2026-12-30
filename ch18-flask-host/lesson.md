# The Flask Host

Flask is a Python host, like FastAPI, but it's older and smaller. You still declare a route with a decorator above a function. Flask doesn't check bodies or describe routes on its own, so this chapter adds the checks by hand and uses flask-smorest for the description.

Before you start, read The Shared Contract. It defines the routes, the quote, the response envelope, the status codes, and the order of the checks that every host must match. This chapter covers only what this framework does differently.

The chapter follows the same six steps as the others: Ping and Test, reading one quote, creating a quote, the errors on create, the description with its Swagger page, and deployment. It ends with its own homework and summary.
