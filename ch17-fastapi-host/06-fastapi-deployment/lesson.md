# Deploying the FastAPI Host

The code you have written runs on your own machine. A real server adds a few things around it, and most of them don't touch the routes at all. This step makes one change to the code and explains the rest.

## Read the address from the environment

```python
if __name__ == "__main__":
    uvicorn.run(app, host=os.environ.get("HOST", "localhost"), port=int(os.environ.get("PORT", "5000")))
```

* `os.environ` holds the environment variables the server starts with. Setting them is how a server host configures an app, without changing the code.
* `os.environ.get` returns the value when the variable is set, and the second argument when it isn't. The lessons still run on port 5000 on localhost.
* `environ` gives you text, so `int` turns the port into a number before uvicorn uses it.
* On a real server, `HOST` is usually set to an address other than `localhost`, so the server can take requests from outside the machine.

## Start it with uvicorn

```pwsh
$env:PORT = "8000"
$env:HOST = "127.0.0.1"
python -m ch15_reference_server.app
```

* uvicorn is the server that runs a FastAPI app. The `__main__` block above starts it for you during a lesson.
* On a real server, you usually start uvicorn from the command line instead, with `uvicorn ch15_reference_server.app:app --host 127.0.0.1 --port 8000`. The part after the colon names the `app` object.

## What a real server changes

* **Hosting.** The app runs on a machine someone else manages, such as a virtual machine or a container platform. Your code stays the same, but where it runs and how it's started do not.
* **Configuration.** Settings such as the port, the host and any secrets come from the environment, so the same code can run in several places.
* **The process that keeps it running.** A server process needs a manager to restart it after a crash and after a reboot. Tools such as systemd or a container platform do that job.
* **More than one worker.** uvicorn can run several worker processes to use more of the machine. The store in this course lives in memory inside each process, so each worker would have its own quotes. Keep one worker until the store is a database.
* **A reverse proxy.** Most real servers put a proxy in front of the app. The proxy takes HTTPS, handles the public address, and forwards each request to the app. uvicorn can read the forwarded address when you tell it which proxies to trust.
* **Public docs.** The `/docs` page shows every route to anyone who can reach the server. A real server can turn the page off by setting `docs_url=None` when the app is created, or keep it behind a login.
* **Storage.** The store in this course lives in memory, so every quote is lost when the process restarts. A real server keeps quotes in a database. The routes don't change, but the store does.

The lessons run this code the way it's written here, so the runner doesn't start a process manager or a proxy for you. Those are the parts you set up on the real server.

## Check it

Stop the server, set `PORT` to `5055` and `HOST` to `127.0.0.1`, then start it again. Open `http://127.0.0.1:5055/ping` in your browser. It should answer, and the old address on port 5000 should not.
