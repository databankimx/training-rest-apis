// test/paths.test.js
//
// Checks the ~~~paths fence: shared text, language tabs, code fences that hold @ lines, and the errors a block can
// have. The last check reads every lesson in the real course, so a bad block fails here, not on a learner's screen.

'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

const { createRenderer, pathsErrors } = require('../core/markdown');
const { loadCatalog } = require('../core/catalog');

const courseRoot = path.resolve(__dirname, '..', '..');

const VALID = [
  '@all',
  'Shared text.',
  '',
  '@csharp',
  'C# words.',
  '',
  '@python',
  'Python words.',
  '',
  '@javascript',
  'JavaScript words.',
  '',
].join('\n');

test('a valid paths block has no errors', () => {
  assert.deepEqual(pathsErrors(VALID), []);
});

test('shared text renders once, and each language gets a pane behind one set of tabs', () => {
  const html = createRenderer().render(`~~~paths\n${VALID}~~~\n`);
  assert.equal(html.split('Shared text.').length - 1, 1, 'the shared text appears once');
  const buttons = html.match(/<button type="button" class="language-tab" data-language="[a-z]+">/g) || [];
  assert.deepEqual(buttons.map((b) => b.match(/data-language="([a-z]+)"/)[1]), ['csharp', 'python', 'javascript']);
  assert.equal((html.match(/data-examples/g) || []).length, 1, 'one tab group');
  for (const language of ['csharp', 'python', 'javascript']) {
    assert.ok(html.includes(`<div class="example-pane" data-language="${language}" hidden>`), `a pane for ${language}`);
  }
});

test('a line beginning with @ inside a code fence is code, not a marker', () => {
  const source = [
    '@csharp', 'Example:', '', '```csharp', '@python', '```', '',
    '@python', 'Py.', '', '@javascript', 'JS.', '',
  ].join('\n');
  assert.deepEqual(pathsErrors(source), []);
  const html = createRenderer().render(`~~~paths\n${source}~~~\n`);
  assert.ok(html.includes('@python'), 'the line stays in the code');
});

test('a tab group needs every course language, and says which is missing', () => {
  const errors = pathsErrors('@csharp\nC#.\n\n@python\nPython.\n');
  assert.deepEqual(errors, ['a tab group is missing JavaScript']);
});

test('an unknown language marker is an error', () => {
  assert.deepEqual(pathsErrors('@java\nx\n@csharp\ny\n'), ['unknown marker @java', 'a tab group is missing Python, JavaScript']);
});

test('text before the first marker is an error', () => {
  assert.ok(pathsErrors('Loose text.\n@all\nOK.\n').includes('text comes before the first @ marker'));
});

test('an empty section is an error', () => {
  assert.ok(pathsErrors('@all\n\n@csharp\n\n@python\nx\n@javascript\ny\n').some((e) => e.includes('empty')));
});

test('a block with no markers is an error', () => {
  assert.deepEqual(pathsErrors('Just text.'), ['text comes before the first @ marker', 'no @ markers']);
});

test('a broken block renders its error, not its content', () => {
  const html = createRenderer().render('~~~paths\n@csharp\nonly C#\n~~~\n');
  assert.match(html, /quiz-error/);
  assert.ok(!html.includes('only C#'));
});

test('every paths block in the real course is valid', () => {
  const problems = [];
  for (const chapter of loadCatalog(courseRoot)) {
    const files = [path.join(courseRoot, chapter.id, 'lesson.md'), ...chapter.steps.map((step) => path.join(step.dir, 'lesson.md'))];
    for (const file of files) {
      const text = fs.readFileSync(file, 'utf8');
      const pattern = /^~~~paths\n([\s\S]*?)^~~~$/gm;
      let match;
      while ((match = pattern.exec(text)) !== null) {
        for (const error of pathsErrors(match[1])) problems.push(`${path.relative(courseRoot, file)}: ${error}`);
      }
    }
  }
  assert.deepEqual(problems, []);
});
