# The Express Host

Express is a JavaScript host. Each route is one line that names a method, a path, and the function that answers it. Express doesn't check bodies or describe routes on its own, so this chapter shows how the host does both by hand, and how its description is written.

Before you start, read The Shared Contract. It defines the routes, the quote, the response envelope, the status codes, and the order of the checks that every host must match. This chapter covers only what this framework does differently.

The chapter follows the same six steps as the others: Ping and Test, reading one quote, creating a quote, the errors on create, the description with its Swagger page, and deployment. It ends with its own homework and summary.
