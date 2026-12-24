# When an Action Fits

The last two lessons compared an action with a resource for the same loan. The calculation answered and forgot. The quote answered and kept its answer. This lesson turns that comparison into a set of questions you can ask about any job the client needs done.

## Four questions

Ask these in order. The first one that gives a clear answer usually settles the design.

* **Does the result have to be kept?** If the server needs to hold the answer, it's a resource. If the answer can be worked out again from the inputs, it's probably an action.
* **Will the caller come back to it?** A caller who reads the result again, changes it, or refers to it later needs an address for it. That's a resource.
* **Does the job change something that already exists?** Changing an existing quote is a request to a resource. Accepting a quote changes its status, so it belongs on the quote, as the lesson Acceptance as a Resource shows.
* **Would a second identical request create a second thing?** Each create makes a new resource with its own Id. A calculation can be sent a hundred times and nothing piles up.

## How the names follow the design

Resources have nouns in their addresses: `/loan-quotes`, `/loan-quotes/{id}`. The noun is the thing the server holds, and the method says what to do with it.

Actions can name the work in the address, because no thing is held afterward. `/calculate-payment` is a verb phrase with no Id, and that's the signal that the route is an action. A caller reading the address knows the server does a job and keeps nothing.

The rule goes both ways. A verb in the address is a warning sign for a resource, and it's allowed for an action only because the action keeps nothing.

## Examples

The table applies the questions to some jobs a loan client might need.

| The job | Is anything kept? | The design |
| --- | --- | --- |
| Work out a payment for some terms | No | An action, `POST /calculate-payment` |
| Save a quote for the customer | Yes | A resource, `POST /loan-quotes` |
| Read a saved quote again | Yes, already kept | A resource, `GET /loan-quotes/{id}` |
| Accept a quote the customer chose | Yes, the status changes | A sub-resource, `POST /loan-quotes/{id}/acceptance` |
| Check whether a rate is in range | No | An action, `POST /check-rate` |

The last row is an action even though the job is a check. A check that returns an answer and keeps nothing is still an action, whatever it's called.

## When neither design is clean

Some jobs don't fit either shape well. Sending a reminder to a customer changes the world outside the server, and it's not something you can read back in the same way. The usual answer is to keep a record of the reminder as a resource, even when the caller only asked for an action. That way the caller can check that the reminder went out. The later chapters on idempotency come back to this kind of case.

## The short rule

Use an action when the server does a job and keeps nothing, and name it with a verb. Use a resource when the server keeps something the caller will come back to, and name it with a noun. When you're unsure, ask whether the caller will need to read the result again. If they will, make it a resource.
