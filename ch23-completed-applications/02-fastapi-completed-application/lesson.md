# FastAPI Completed Application

This step opens the finished FastAPI host in VS Code, runs it, and checks it. The host is the FastAPI host from The FastAPI Host, with the page from Serve the Page and the checks from FastAPI Console Harness.

## Open the project

* Open VS Code, then choose File, Open Folder, and open the `projects\fastapi` folder at the root of the course.
* Open a terminal in VS Code with Terminal, New Terminal.
* You will see `ch15_reference_server`, `loancalculator`, `static`, `tests`, `harness.py`, and `requirements.txt`.

## Activate the course environment

The course root has a virtual environment, `.venv`, with the versions these projects pin. From this project's folder, the path `..\..\.venv` climbs two levels to the course root.

```pwsh
..\..\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
```

The install does nothing when the packages are already there, so it is safe to run. It matters on a machine that has no course environment yet.

If PowerShell refuses to run the activation script, the tool is protecting you from scripts you did not read. Read the file, and then allow scripts for your user account with `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`.

## Start the host

Run the host as a module, so Python finds the `ch15_reference_server` and `loancalculator` folders.

```pwsh
python -m ch15_reference_server.app
```

Leave this terminal running. Open [http://localhost:5000](http://localhost:5000) in your browser. The page shows the form and the Location link.

## Run the tests

Open a second terminal in VS Code, with the plus button in the terminal panel. Activate the environment in that terminal too, then run the tests. The host must still be running in the first terminal.

```pwsh
..\..\.venv\Scripts\Activate.ps1
python -m pytest tests/test.py
```

The last line of the output should show the number of tests that passed and no failures.

## Run the harness

Still in the second terminal:

```pwsh
python harness.py
```

The harness prints a PASS or FAIL line for each check, and then a final count.

## What changed from the lessons

* `app.py` uses the same routes as The FastAPI Host. It also mounts the `static` folder at `/static`, and sends `index.html` at `/`.
* The host reads `PORT` and `HOST` from the environment. Without them, it listens on `localhost` and port `5000`.
* `requirements.txt` pins the versions the lessons were checked with.
* The loan calculations live in `loancalculator`, the same as the samples.

## Stop the host

Go to the first terminal and press Ctrl+C.
