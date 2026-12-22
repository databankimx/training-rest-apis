# Flask Completed Application

This step opens the finished Flask host in VS Code, runs it, and checks it. The host is the one from Chapter 15, with the page from Chapter 17 and the harness from Chapter 16.

## Open the project

* Open VS Code, then choose File, Open Folder, and open `projects\flask` in this chapter's folder.
* Open a terminal in VS Code with Terminal, New Terminal.
* You will see `ch15_reference_server`, `loancalculator`, `static`, `tests`, `harness.py`, and `requirements.txt`.

## Activate the course environment

The repository root already has a virtual environment, `.venv`, with the versions these projects pin. Activate it from this project's folder. The `..\..\..` path climbs from `projects\flask` to the repository root.

```pwsh
..\..\..\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
```

The install does nothing when the packages are already there, so it is safe to run. It matters on a machine that has no course environment yet.

The requirements include `flask-smorest` and `marshmallow`, which build the description. You do not need to install them yourself.

## Start the host

```pwsh
python -m ch15_reference_server.app
```

Leave this terminal running. Open `http://localhost:5000` in your browser. The page shows the form and the Location link.

## Run the tests

Open a second terminal in VS Code. Activate the environment there too, and keep the host running in the first terminal.

```pwsh
..\..\..\.venv\Scripts\Activate.ps1
python -m pytest tests/test.py
```

You should see eight tests pass.

## Run the harness

Still in the second terminal:

```pwsh
python harness.py
```

The harness prints twelve PASS lines and a final count.

## What changed from the lessons

* `app.py` sends `index.html` at `/` with `send_from_directory`, and sets `static_folder` to `None`, so Flask does not serve the folder on its own.
* The host reads `PORT` and `HOST` from the environment, and listens on `localhost:5000` when they are not set.
* The description is built by `flask-smorest`, so the same contract appears at `/openapi.json` and `/docs`.
* The loan calculations live in `loancalculator`, the same as the samples.

## Stop the host

Go to the first terminal and press Ctrl+C.
