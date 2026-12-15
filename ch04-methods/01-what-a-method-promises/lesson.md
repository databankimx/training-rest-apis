# What a Method Promises

Two words describe what a method promises about the server.

* A method is **safe** if calling it doesn't change anything on the server. Reading a quote is safe. Creating one isn't.
* A method is **idempotent** if calling it several times leaves the server in the same state as calling it once. Setting a quote's term to 24 is idempotent. Adding a quote is not, because each call adds another one.

Here's how the five methods in this chapter line up:

| Method | Safe | Idempotent | What it does to a quote |
|---|---|---|---|
| `GET` | Yes | Yes | Reads it |
| `POST` | No | No | Creates one |
| `PUT` | No | Yes | Replaces all of its terms |
| `PATCH` | No | Not guaranteed | Changes some of its terms |
| `DELETE` | No | Yes | Removes it |

Notice that "idempotent" is about the server's state, not the answer. A second `DELETE` of the same quote answers differently from the first one. The first answers `204 No Content`, and the second answers `404 Not Found`. The server ends up with no quote either way, so `DELETE` is idempotent.

> **Common mistake.** People hear "idempotent" and expect the same response each time. The response can change. What must stay the same is what's stored.

> **Aside: why safe matters beyond style.** A caller, a cache, or a search crawler may repeat a safe method whenever it likes, because nothing changes when it does. An unsafe method repeated by a cache could create a second quote without anyone asking for one. That's one reason the method has to match what the call does.

---
