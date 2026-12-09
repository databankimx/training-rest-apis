# 3. Naming Resources and URLs

A URL is the address of a thing. In Chapter 2 you met `/loan-quotes` and `/loan-quotes/{id}`, and you may have wondered why they look the way they do. A name that's easy to guess makes an API easy to use, and a name that's hard to guess makes every caller read the documentation. This chapter covers the naming rules for URLs. It doesn't cover methods, status codes, or bodies. Those are the next three chapters.

The rules are short, and they follow from one idea: the URL names the thing, and the method says what to do with it. That idea comes from REST, which treats each resource as something with its own address. The address stays the same whether you read the resource, change it, or delete it, and only the method changes. A URL that names a verb, such as `/create-loan-quote`, pushes that job into the address, and then every caller has to learn a new address for each action. Keeping the address on the noun means the method does the work, so a learner who knows the methods can use any resource without learning its names afresh.

**Libraries.** This chapter uses no packages.
