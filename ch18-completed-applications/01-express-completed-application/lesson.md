# Express Completed Application

This step opens the finished Express host in VS Code, runs it, and checks it. The host is the one from Chapter 15, with the page from Chapter 17 and the harness from Chapter 16.

## Open the project

* Open VS Code, then choose File, Open Folder, and open `projects\express` in this chapter's folder.
* Open a terminal in VS Code with Terminal, New Terminal.
* You will see `server.js`, `store.js`, `openapi.yaml`, `package.json`, the `static` folder, the `loancalculator` folder, the `tests` folder, and `harness.js`.

## Install the packages

Run this once in the project folder. It reads `package.json` and downloads Express, Swagger UI, and the YAML reader.

```pwsh
npm install
```

## Start the host

```pwsh
npm start
```

Leave this terminal running. Open `http://localhost:5000` in your browser. The page shows the form and the Location link, the same as the step in Chapter 17.

## Run the tests

Open a second terminal in VS Code with the plus button in the terminal panel. The host must still be running in the first terminal.

```pwsh
npm test
```

You should see four tests pass. The tests check the description, the Swagger page, the read-one answer, and the create answer.

## Run the harness

Still in the second terminal:

```pwsh
npm run harness
```

The harness prints twelve PASS lines and a final count. It checks the same answers as the harness in Chapter 16.

## What changed from the lessons

* `server.js` serves the page with `express.static` at `/static`, and sends `index.html` at `/`.
* The host reads `PORT` and `HOST` from the environment, and listens on `localhost:5000` when they are not set.
* `package.json` lists the three packages the host needs, and it defines `start`, `test`, and `harness` scripts, so you do not have to type the file names.
* The page's script uses relative addresses, such as `/loan-quotes`, because the host serves the page. That keeps CORS out of the project.

## Stop the host

Go to the first terminal and press Ctrl+C.
