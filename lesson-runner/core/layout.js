// core/layout.js
//
// The course layout the runner expects. Every course-specific folder name and language list is kept here, so the rest of the
// runner doesn't depend on one tutorial's folders. The paths are relative to the course root.

'use strict';

const path = require('node:path');

// The languages the course uses, in the order the tabs show them.
const LANGUAGES = ['csharp', 'python', 'javascript'];
const LABELS = { csharp: 'C#', python: 'Python', javascript: 'JavaScript' };

// The shared library each language has. Learners edit a copy of it in the run folder, under the name `loancalculator`.
const LIBRARY = {
  csharp: { folder: ['samples', 'csharp', 'LoanCalculator'], extension: 'cs', copyName: 'loancalculator', comment: '//' },
  python: { folder: ['samples', 'python', 'loancalculator'], extension: 'py', copyName: 'loancalculator', comment: '#' },
  javascript: { folder: ['samples', 'javascript', 'loancalculator'], extension: 'js', copyName: 'loancalculator', comment: '//' },
};

// The C# library's project file, which every C# run references.
const CSHARP_LIBRARY_PROJECT = ['samples', 'csharp', 'LoanCalculator', 'LoanCalculator.csproj'];
// The folder Python adds to its import path, so `import loancalculator` finds the package.
const PYTHON_PATH = ['samples', 'python'];
// The JavaScript sample folder, with its package.json and installed packages.
const JAVASCRIPT_SAMPLES = ['samples', 'javascript'];
// The folder TRAINING_DATA points at, for the files a lesson works with.
const DATA_FOLDER = ['samples', 'data'];
// The Python environment setup creates at the course root.
const PYTHON_ENVIRONMENT = ['.venv', 'Scripts', 'python.exe'];
// Folders the output view leaves out of the file list.
const OUTPUT_SKIP_FOLDERS = ['bin', 'obj', '__pycache__', '.venv', 'node_modules', 'loancalculator'];

function inCourse(courseRoot, parts) {
  return path.join(courseRoot, ...parts);
}

module.exports = {
  LANGUAGES,
  LABELS,
  LIBRARY,
  CSHARP_LIBRARY_PROJECT,
  PYTHON_PATH,
  JAVASCRIPT_SAMPLES,
  DATA_FOLDER,
  PYTHON_ENVIRONMENT,
  OUTPUT_SKIP_FOLDERS,
  inCourse,
};
