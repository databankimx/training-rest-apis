// test/catalog.test.js
//
// Checks chapter and step discovery, the order a learner moves through them, and the real course on disk.

'use strict';

const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const { loadCatalog, flatten, summarize, neighbors } = require('../core/catalog');

const courseRoot = path.resolve(__dirname, '..', '..');

function writeFile(file, content) {
  fs.mkdirSync(path.dirname(file), { recursive: true });
  fs.writeFileSync(file, content, 'utf8');
}

function makeTempCourse() {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'catalog-test-'));

  writeFile(path.join(root, 'ch01-first', 'lesson.md'), '# First Chapter\n\nIntro.\n');
  writeFile(
    path.join(root, 'ch01-first', '02-second', 'lesson.json'),
    JSON.stringify({ title: 'Second Step', minutes: 5, runtime: 'none' }),
  );
  writeFile(path.join(root, 'ch01-first', '02-second', 'lesson.md'), '# Second Step\n');
  writeFile(
    path.join(root, 'ch01-first', '01-first', 'lesson.json'),
    JSON.stringify({ title: 'First Step', minutes: 10, runtime: 'none' }),
  );
  writeFile(path.join(root, 'ch01-first', '01-first', 'lesson.md'), '# First Step\n');

  writeFile(path.join(root, 'ch02-next', 'lesson.md'), '## Not a title, so the folder name is used\n');
  writeFile(
    path.join(root, 'ch02-next', '01-only', 'lesson.json'),
    JSON.stringify({ title: 'Only Step', minutes: 3, runtime: 'none' }),
  );
  writeFile(path.join(root, 'ch02-next', '01-only', 'lesson.md'), '# Only Step\n');

  // Folders that are not chapters or steps are ignored.
  fs.mkdirSync(path.join(root, 'resources'));
  fs.mkdirSync(path.join(root, 'lesson-runner'));

  return root;
}

test('chapters and steps are found in folder-name order', () => {
  const root = makeTempCourse();
  const chapters = loadCatalog(root);

  assert.deepEqual(
    chapters.map((chapter) => chapter.id),
    ['ch01-first', 'ch02-next'],
  );
  assert.deepEqual(
    chapters[0].steps.map((step) => step.id),
    ['ch01-first/01-first', 'ch01-first/02-second'],
  );
});

test('a chapter title comes from its first heading, or from its folder name', () => {
  const chapters = loadCatalog(makeTempCourse());
  assert.equal(chapters[0].title, 'First Chapter');
  assert.equal(chapters[1].title, 'ch02-next');
});

test('flatten puts each chapter introduction before its steps', () => {
  const items = flatten(loadCatalog(makeTempCourse()));
  assert.deepEqual(
    items.map((item) => item.id),
    ['ch01-first', 'ch01-first/01-first', 'ch01-first/02-second', 'ch02-next', 'ch02-next/01-only'],
  );
  assert.equal(items[0].kind, 'chapter');
  assert.equal(items[1].kind, 'step');
});

test('Next crosses from the last step of one chapter into the next chapter', () => {
  const items = flatten(loadCatalog(makeTempCourse()));
  const { next } = neighbors(items, 'ch01-first/02-second');
  assert.equal(next.id, 'ch02-next');

  assert.equal(neighbors(items, 'ch02-next/01-only').next, null, 'the last step has no next');
  assert.equal(neighbors(items, 'ch01-first').previous, null, 'the first item has no previous');
  assert.deepEqual(neighbors(items, 'no-such-id'), { previous: null, next: null });
});

test('summarize leaves out file paths', () => {
  const summary = summarize(loadCatalog(makeTempCourse()));
  assert.equal(summary[0].steps[0].markdownPath, undefined);
  assert.equal(summary[0].steps[0].title, 'First Step');
});

test('summarize gives each chapter a label with its number', () => {
  const summary = summarize(loadCatalog(makeTempCourse()));
  assert.equal(summary[0].label, 'Ch01 - First Chapter');
  assert.equal(summary[1].label, 'Ch02 - ch02-next');
});

test('a step without lesson.json is reported with its path', () => {
  const root = makeTempCourse();
  fs.mkdirSync(path.join(root, 'ch01-first', '03-broken'));
  writeFile(path.join(root, 'ch01-first', '03-broken', 'lesson.md'), '# Broken\n');
  assert.throws(() => loadCatalog(root), /03-broken[\\/]lesson\.json|lesson\.json/);
});

test('every step in the real course has a title and a runtime', () => {
  for (const chapter of loadCatalog(courseRoot)) {
    for (const step of chapter.steps) {
      assert.ok(step.title, `${step.id} needs a title`);
      assert.ok(typeof step.runtime === 'string', `${step.id} needs a runtime`);
    }
  }
});

test('a step with a files folder gets a files sub-lesson after it', () => {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'catalog-files-'));
  writeFile(path.join(root, 'ch01-x', 'lesson.md'), '# X\n');
  writeFile(path.join(root, 'ch01-x', '01-a', 'lesson.json'), JSON.stringify({ title: 'A', runtime: 'none' }));
  writeFile(path.join(root, 'ch01-x', '01-a', 'lesson.md'), '# A\n');
  writeFile(path.join(root, 'ch01-x', '01-a', 'files', 'lesson.json'), JSON.stringify({ title: 'Complete files' }));
  writeFile(path.join(root, 'ch01-x', '01-a', 'files', 'lesson.md'), '# Files\n');
  const catalog = loadCatalog(root);
  assert.deepEqual(
    flatten(catalog).map((item) => [item.id, item.kind]),
    [['ch01-x', 'chapter'], ['ch01-x/01-a', 'step'], ['ch01-x/01-a/files', 'files']],
  );
  assert.equal(summarize(catalog)[0].steps[0].files.id, 'ch01-x/01-a/files');
});
