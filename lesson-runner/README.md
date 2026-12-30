# Lesson runner

The lesson runner for the REST APIs tutorial. It shows the chapters, the steps, quizzes, language tabs (C#, Python, and JavaScript), homework, and the Run and Check buttons.

## Requirements

* Windows 10 or 11
* Node.js 24 or later

## Running

From this folder:

```pwsh
npm install
npm test
npm start
```

`npm test` runs the runner's own tests. It also checks every quiz in the course: each one must have exactly one correct choice.
