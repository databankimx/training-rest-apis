# Summary: Storing Resources

This summary lists the store's rules. It has no explanations, so use the earlier steps for the reasons.

## Rules

* The store is a dictionary keyed by the quote's `Id`.
* `create` gives the quote a new GUID `Id`, works out its payment, and keeps it.
* `get` returns the quote, or nothing when the `Id` isn't stored.
* `update` keeps the `Id`, works out the payment for the new terms, and returns nothing for an unknown `Id`.
* `list_all` returns every stored quote, and it has no paging yet.
* `delete` returns whether it removed a quote.
* `schedule` builds the rows from the stored terms, or returns nothing for an unknown `Id`.
* The store is lost when the program stops, and copies of the program don't share it.

## Check yourself

```quiz
What does get return when the Id isn't in the store?
○ A quote with zero values.
→ A quote with zero values would look like a real answer. The store returns nothing instead.
○ An error that stops the program.
→ An unknown Id is an ordinary answer, and the endpoint turns it into a 404.
◉ Nothing: None in Python, null in JavaScript and C#.
→ Right. The caller checks for it and decides what to say.
○ The first quote the store ever created.
→ The store doesn't guess. It returns the quote whose Id matches, or nothing.
```

```quiz
Why does the C# store take a lock around every change?
○ Because a lock makes the payment more accurate.
→ The lock only protects the dictionary. The arithmetic is the same either way.
◉ So two requests running at the same time can't damage the dictionary.
→ Right. ASP.NET Core can run requests in parallel, and a dictionary isn't safe to change from two places at once.
○ Because C# requires a lock for GUIDs.
→ GUIDs don't need a lock. The dictionary does.
○ Because the store saves each quote to a file.
→ The store saves nothing to a file. Nothing in this chapter does.
```

```quiz
What happens to the quotes when the program stops?
○ They are saved to a file, and the next run loads them.
→ This store doesn't write to a file.
○ They wait in a database until the next run.
→ This tutorial has no database.
○ They are copied to a second copy of the program.
→ Copies don't share memory, so a second copy starts with an empty store.
◉ They are lost.
→ Right. The dictionary lives in memory, and memory is cleared when the program stops.
```

---
