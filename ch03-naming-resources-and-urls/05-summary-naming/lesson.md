# Summary: Naming

This summary lists the naming rules. It has no explanations, so use the earlier steps for the reasons.

## Rules

* Resources are named with plural nouns: `/loan-quotes`.
* A single item is the collection URL with an identifier: `/loan-quotes/{id}`.
* Actions are named with verb phrases: `/calculate-payment`.
* URLs are lowercase kebab-case, with no file extensions.
* No trailing slash: `/loan-quotes`, not `/loan-quotes/`.
* Nest at most one level: `/loan-quotes/{id}/schedule`.
* Methods, not URLs, carry the verb for resources.

## Endpoints

* `/ping`
* `/test`
* `/loan-quotes`
* `/loan-quotes/{id}`
* `/loan-quotes/{id}/schedule`
* `/calculate-payment`
