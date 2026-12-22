# Checklist: Bodies, Storage and Actions

This part covers what a caller sends and receives, where the data lives, and which operations are actions.

## Bodies and errors (Chapter 6)

* [ ] Every body is JSON, and the content type says so.
* [ ] Every response has the same keys for the same kind of answer.
* [ ] Every error has one shape that says what went wrong and where.
* [ ] The error shape is the same on every operation.

## Storing resources (Chapter 7)

* [ ] You have written down where each resource is kept while the service runs.
* [ ] You know what the store's lifetime means: data kept in memory is lost when the process stops.
* [ ] Identifiers are created by the service, and they are unique.
* [ ] The create, read, update and delete operations match the methods in the previous part.

## Actions (Chapter 8)

* [ ] An operation is an action when its answer depends only on its input, and it stores nothing.
* [ ] An action has a clear name, and its body holds all the terms it needs.
* [ ] The action and the resource design do not disagree about the same rule.
