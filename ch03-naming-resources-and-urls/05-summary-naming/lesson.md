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

## Check yourself

```quiz
Which URL names the collection of loan quotes?
○ /loan-quote.
→ Collections use plural nouns, so this name is singular.
◉ /loan-quotes.
→ Right. The plural noun names the collection.
○ /LoanQuotes.
→ URLs are lowercase kebab-case, so capital letters are not used.
○ /loan_quotes/.
→ Underscores are not used, and there is no trailing slash.
```

```quiz
Which URL follows the naming rules for the schedule of one quote?
◉ /loan-quotes/{id}/schedule.
→ Right. It is kebab-case, nests one level, and has no extension.
○ /loan-quotes/{id}/schedule.json.
→ URLs have no file extensions. The Content-Type header says what the body is.
○ /get-schedule/{id}.
→ The name starts with a verb, and it does not nest under the quote.
○ /loan-quotes/{id}/schedule/rows/{n}.
→ That nests two levels, and the calculator stops at one.
```

```quiz
Why does a URL name a noun for a resource?
○ Because nouns are shorter than verbs.
→ Length is not the reason.
○ Because the server requires nouns.
→ The server accepts any path, but the naming rules make the API easier to use.
◉ So the method can say what to do with the same address.
→ Right. The address stays the same, and GET, POST, or DELETE says what happens to it.
○ Because verbs are not allowed in HTTP.
→ HTTP allows verbs in methods. The rule is about the address.
```
