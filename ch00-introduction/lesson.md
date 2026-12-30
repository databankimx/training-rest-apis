# 0. Introduction

This tutorial teaches you how to design and build a REST API, one platform at a time. Every chapter uses the same small service: a loan calculator. You send it the terms of a loan, and it sends back the monthly payment. That's all it does. There is no database, no call to another service, and no account to set up, so you can check every answer with a calculator. Your calculator will not judge you for it.

Chapter 0 writes no code. Instead, it writes the specification for the calculator: what each endpoint does, what a request and a response look like, what the rules are, and which status codes come back in each situation. The later chapters build toward that specification, so it's worth reading slowly.

Each lesson in this chapter covers one item in the specification and explains why it was settled the way it was. You'll see the reasons, including the options we turned down. The last lesson is a summary that lists the final specification without the reasons, so you have one page to come back to when you forget what you decided.

You don't need to have built a web service before. Chapter 1 explains HTTP from the beginning. You do need to be comfortable reading JSON, which is the text format every request and response in this tutorial uses.

**Libraries.** This chapter uses no packages.
