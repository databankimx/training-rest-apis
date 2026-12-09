# Identifiers

A quote needs an address, and the address needs an identifier at the end of it. Chapter 1 showed one: `Location: /loan-quotes/3f2a9c1e-8b7d-4e6a-9f10-2c5d8e7b1a44`. The GUID in that path is the quote's `Id`.

The server makes the `Id`, not the caller. There are two reasons.

* The caller's `RequestId` is a label the caller picks for matching a response to a request. Two callers can send the same one, so it can't tell quotes apart.
* The server knows what it has already stored. A caller doesn't, so only the server can promise that a new `Id` is new.

A GUID (also called a UUID) is a 128-bit value written as 32 hexadecimal digits in five groups. You don't have to coordinate with anyone to make one, and the chance of two generators producing the same value is so small that APIs treat it as zero. Each language has a generator in its standard library: `Guid.NewGuid()` in C#, `uuid.uuid4()` in Python, and `randomUUID()` in Node.js. None of them needs a package.

> **Aside: why not a counter?** A counter that goes 1, 2, 3 is easy to read, but it tells a caller how many quotes exist, which may be information you'd rather keep private. It also falls apart as soon as two copies of the program run, because each copy starts counting from 1. A GUID doesn't care how many copies there are.

---
