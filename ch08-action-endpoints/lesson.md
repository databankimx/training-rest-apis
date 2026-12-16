# Action Endpoints

Chapters 3 to 7 built resources: quotes you create, read, change, delete, and accept. Each has its own address, and the HTTP method says what to do with it. Not everything a client needs fits that shape. Sometimes the client wants the server to do a job and send back an answer, and nothing is kept.

This chapter is about those jobs. You'll see how to name an action, how the same calculation can be an action or a resource, and when an action is the right design. The running example is still the loan calculator, so you'll reuse the same terms and the same server from Chapter 7.

The steps run in order, and each one uses the same server. The first steps are about the calculation. The next one is about acceptance, which you already built as a sub-resource in Chapter 7, and the last steps are homework and a summary.
