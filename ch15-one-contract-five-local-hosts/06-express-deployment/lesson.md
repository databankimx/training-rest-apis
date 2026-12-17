# Deploying the Express Host

The code you have written runs on your own machine. A real server adds a few things around it, and most of them don't touch the routes at all. This step makes one change to the code and explains the rest.

## Read the address from the environment

```javascript
const port = Number(process.env.PORT ?? 5000);
const host = process.env.HOST ?? "localhost";
app.listen(port, host, () => {
  console.log(`Now listening on http://${host}:${port}`);
});
```

* `process.env` holds the environment variables the server starts with. Setting them is how a server host configures an app, without changing the code.
* `??` uses the value on the right when the variable isn't set. The lessons still run on port 5000 on localhost.
* On a real server, `HOST` is usually set to an address other than `localhost`, so the server can take requests from outside the machine.

## What a real server changes

* **Hosting.** The app runs on a machine someone else manages, such as a virtual machine or a container platform. Your code stays the same, but where it runs and how it's started do not.
* **Configuration.** Settings such as the port, the host and any secrets come from the environment, so the same code can run in several places.
* **The process that keeps it running.** A server process needs a manager to restart it after a crash and after a reboot. Tools such as systemd, PM2 or a container platform do that job.
* **A reverse proxy.** Most real servers put a proxy in front of the app. The proxy takes HTTPS, handles the public address, and forwards each request to the app. The app then sees the requests the proxy sends it.
* **Production settings.** Express runs in development mode unless `NODE_ENV` is set to `production`, and production mode turns off the detailed error messages. Set it on the real server.
* **Storage.** The store in this course lives in memory, so every quote is lost when the process restarts. A real server keeps quotes in a database. The routes don't change, but the store does.

The lessons run this code the way it's written here, so the runner doesn't start a process manager or a proxy for you. Those are the parts you set up on the real server.
