# Express Completed Application

This step opens the finished Express host in VS Code, runs it, and checks it. The host is the Express host from The Express Host, with the page from Serve the Page and the checks from Express Console Harness.

## Open the project

* Open VS Code, then choose File, Open Folder, and open the `projects\express` folder at the root of the course.
* Open a terminal in VS Code with Terminal, New Terminal.
* You will see `server.js`, `store.js`, `openapi.yaml`, `package.json`, `seed-quotes.json`, the `static` folder, the `loancalculator` folder, the `tests` folder, and `harness.js`.

## Install the packages

Run this once in the project folder. It reads `package.json` and downloads Express, Swagger UI, and the YAML reader.

```pwsh
npm install
```

## Start the host

```pwsh
npm start
```

Leave this terminal running. Open [http://localhost:5000](http://localhost:5000) in your browser. The page shows the form and the Location link, the same as the page in Serve the Page.

## Run the tests

Open a second terminal in VS Code with the plus button in the terminal panel. The host must still be running in the first terminal.

```pwsh
npm test
```

The tests check the answers the host gives for the description, the read-one route, and the create route. The last lines of the output should show `# fail 0`.

## Run the harness

Still in the second terminal:

```pwsh
npm run harness
```

The harness prints a PASS or FAIL line for each check, and then a final count. It checks the same answers as Express Console Harness.

## What changed from the lessons

* `server.js` serves the page with `express.static` at `/static`, and sends `index.html` at `/`.
* The host reads `PORT` and `HOST` from the environment. Without them, it listens on `127.0.0.1` and port `5000`.
* `package.json` lists the packages the host needs, and it defines `start`, `test`, and `harness` scripts, so you do not have to type the file names.
* The page's script uses relative addresses, such as `/loan-quotes`, because the host serves the page. That keeps CORS out of the project.

## Stop the host

Go to the first terminal and press Ctrl+C.
