# What a Host May Change

Some parts of a host belong to the framework, and some belong to the contract. The host chapters show each framework's way of handling the first group.

A host may choose:

* How routes are declared, such as attributes, decorators, or one call for each route.
* How the body is read and checked, by hand, with models, or with middleware.
* How errors are produced, as long as the envelope and the messages match.
* How the description is built, and which tool serves the Swagger page.
* How the port and the host address are set when the server starts.
* How the files are arranged in the project.

A host must keep:

* The routes, their methods, and their paths.
* The field names and the rules for each loan term.
* The status codes, and the answer each one means.
* The response envelope, with `Errors` as an array that is never `null`.
* The order of the checks, and the wording of each message.
* The rounding of the payment, to cents.

Each host chapter follows the same six steps: Ping and Test, reading one quote, creating a quote, the errors on create, the description and its Swagger page, and deployment. In each step, the framework's way is the one that may differ. The contract in this chapter is the one that stays put.
