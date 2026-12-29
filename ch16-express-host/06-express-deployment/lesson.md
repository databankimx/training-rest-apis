# Deploying the Express Host

So far the host has listened on `localhost` and port 5000. That is right for your own machine, but a real server needs a different address and a port that it chooses. This step reads both from the environment, so the same code runs on your computer and on a server without any changes.

The complete files for this step are in the Complete files lesson after this one.

## Read the address from the environment

```javascript
const PORT = Number(process.env.PORT ?? 5000);
const HOST = process.env.HOST ?? "localhost";

app.listen(PORT, HOST, () => {
  console.log(`Now listening on http://${HOST}:${PORT}`);
});
```

* `process.env` holds the environment variables the host was started with.
* `??` means "use the value on the left, unless it is missing, and then use the value on the right." When no PORT is set, the host uses 5000.
* `Number` turns the port from text into a number, because `listen` needs a number.

## Start the host with a different port

On your own machine you can change the port without changing the code:

```pwsh
$env:PORT = 5100
node server.js
```

The host now listens on [http://localhost:5100](http://localhost:5100). Setting the variable only lasts for that window, so the next time you start the host it goes back to 5000.

## What a real server changes

The code stays the same, but a real deployment adds more around it:

* The server sets PORT and HOST for you, and often sets HOST to all addresses so that other machines can reach it.
* A proxy or a load balancer usually sits in front of the host. It handles HTTPS, so the host itself often runs over plain HTTP.
* The host runs under a process manager that starts it again if it stops.
* The quotes live in memory here, so a restart puts the seed quotes back. A real deployment keeps them in a database.

None of these changes alters a route, a body, or an answer. That is why the contract matters: a caller sees the same API whichever host is behind it.

## Try it

You can start the host in either of two ways:

* Run `node server.js` in a pwsh window in your project folder.
* Click the **Start server** button in the lesson runner.

With the default settings, open [http://localhost:5000/ping](http://localhost:5000/ping). Then stop it, set PORT to 5100 as shown above, start it again, and open [http://localhost:5100/ping](http://localhost:5100/ping).

## Check it automatically

You can run the tests in either of two ways, with the host running:

* Run `node --test tests/test.js` in a second pwsh window in your project folder.
* Click the **Test** button in the lesson runner.

The tests use the default address. If you started the host on another port, set `BASE_URL` first so the tests find it.
