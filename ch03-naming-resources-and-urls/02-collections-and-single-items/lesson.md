# Collections and Single Items

A resource usually comes in two forms. The collection is all of them, and the single item is one of them. The calculator names both with the same noun, the first in plural and the second with an identifier after it.

* `/loan-quotes` is the collection. `GET` lists the quotes, and `POST` adds one.
* `/loan-quotes/{id}` is one quote. `GET` reads it, `PUT` replaces its terms, and `DELETE` removes it.

The `{id}` in the path is a placeholder. The real value is the GUID you got back when you created the quote, such as `/loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44`.

Use plural nouns for collections, even when the collection has only one item. `/loan-quote` for one quote would make a caller guess which form to use for the list. Plural everywhere means there's only one rule to remember.
