# Deploying the Flask Host

The code you have written runs on your own machine. A real server adds a few things around it, and most of them don't touch the routes at all. This step makes one change to the code and explains the rest.

## Read the address from the environment

```python
if __name__ == "__main__":
    app.run(host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

* `os.environ` holds the environment variables the server starts with. Setting them is how a server host configures an app, without changing the code.
* `os.environ.get` returns the value when the variable is set, and the second argument when it isn't. The lessons still run on port 5000 on localhost.
* `int` turns the port text into a number before Flask uses it.

## Use a server built for production

Flask's built-in server is for development. It handles one request at a time in the way that's easy to debug, and it isn't meant to face the internet. A real server runs the app through a WSGI server, which is a program built for that job.

```pwsh
waitress-serve --listen=127.0.0.1:8000 ch15_reference_server.app:app
```

* `waitress-serve` is one WSGI server that runs on Windows. On Linux, gunicorn does the same job, with `gunicorn -b 127.0.0.1:8000 ch15_reference_server.app:app`.
* The part after the last space names the module and the `app` object, the same way the uvicorn command does for FastAPI.
* The WSGI server replaces the `app.run` call, so the `__main__` block is only for the lessons.

## What a real server changes

* **Hosting.** The app runs on a machine someone else manages, such as a virtual machine or a container platform. Your code stays the same, but where it runs and how it's started do not.
* **Configuration.** Settings such as the port, the host and any secrets come from the environment, so the same code can run in several places.
* **Debug mode.** Flask's debug mode shows the traceback to anyone who makes a request. Keep it off on a real server. The lessons don't turn it on.
* **The process that keeps it running.** A server process needs a manager to restart it after a crash and after a reboot. Tools such as systemd, a Windows service or a container platform do that job.
* **More than one worker.** A WSGI server can run several worker processes. The store in this course lives in memory inside each process, so each worker would have its own quotes. Keep one worker until the store is a database.
* **A reverse proxy.** Most real servers put a proxy in front of the app. The proxy takes HTTPS, handles the public address, and forwards each request to the app.
* **Public docs.** The `/docs` page shows every loan quote route to anyone who can reach the server. A real server can keep the page behind a login, or leave it out of the build.
* **Storage.** The store in this course lives in memory, so every quote is lost when the process restarts. A real server keeps quotes in a database. The routes don't change, but the store does.

The lessons run this code the way it's written here, so the runner doesn't start a WSGI server, a process manager or a proxy for you. Those are the parts you set up on the real server.

## Check it

Stop the server, set `PORT` to `5055` and `HOST` to `127.0.0.1`, then start it again. Open `http://127.0.0.1:5055/ping` in your browser. It should answer, and the old address on port 5000 should not.
