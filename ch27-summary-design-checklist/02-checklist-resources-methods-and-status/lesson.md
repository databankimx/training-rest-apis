# Checklist: Resources, Methods and Status Codes

Work through this part first. Its answers set the URLs, the methods and the codes that every later part depends on.

## Resources and URLs
* [ ] Each part of the service is either a resource or an action. You have written down which, and why.
* [ ] Each resource has a plural noun for its collection, such as `/loan-quotes`.
* [ ] Each resource has an identifier in its URL, such as `/loan-quotes/{id}`.
* [ ] Nesting is used only when one resource cannot exist without its parent.
* [ ] The URLs contain no verbs for resources. A verb belongs in an action's name, such as `calculate-payment`.

## Methods
* [ ] GET reads, and it changes nothing.
* [ ] POST creates a resource or runs an action that is not a plain read.
* [ ] PUT replaces a whole resource, and PATCH changes part of it.
* [ ] DELETE removes a resource.
* [ ] You have written down which methods are safe, and which are idempotent.

## Status codes
* [ ] 200 means the request worked and the body has the answer.
* [ ] 201 means a resource was created, and the response says where it is.
* [ ] 204 means the request worked and there is no body.
* [ ] 400 means the request is malformed, such as a body that is not JSON.
* [ ] 404 means the resource does not exist.
* [ ] 409 means the request conflicts with the current state.
* [ ] 400 also covers a well-formed request that breaks a loan rule. The contract uses one code for both, so the error list tells the caller which problem it was.
* [ ] 500 means the service failed, not the caller.
* [ ] No response has a 200 status with an error in its body.
