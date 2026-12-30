// core/catalog.js
//
// Finds the course's chapters and steps on disk, and works out the order a learner moves through them.
// Chapters are folders named chNN-name at the course root. Each chapter has lesson.md (its introduction)
// and step folders named NN-name, each with lesson.json and lesson.md. Nothing here runs code.

'use strict';

const { serverSettingsFor } = require('./project');

const fs = require('node:fs');
const path = require('node:path');

const CHAPTER_FOLDER = /^ch\d\d-/;
const STEP_FOLDER = /^\d\d-/;

function readJson(file) {
  try {
    return JSON.parse(fs.readFileSync(file, 'utf8'));
  } catch (error) {
    throw new Error(`Could not read ${file}: ${error.message}`);
  }
}

function firstHeading(markdown, fallback) {
  const match = /^#\s+(.+)$/m.exec(markdown);
  return match ? match[1].trim() : fallback;
}

// A step may have a files folder: a sub-lesson with the complete files to copy. It is listed under its step in the menu.
// It has no code to run, so it is loaded like a chapter introduction, with its own markdown.
function loadFilesLesson(stepDir, stepId) {
  const filesDir = path.join(stepDir, 'files');
  const metaPath = path.join(filesDir, 'lesson.json');
  const markdownPath = path.join(filesDir, 'lesson.md');
  if (!fs.existsSync(metaPath) || !fs.existsSync(markdownPath)) return null;
  const meta = readJson(metaPath);
  return {
    id: `${stepId}/files`,
    kind: 'files',
    title: meta.title ?? 'Complete files',
    minutes: null,
    objective: meta.objective ?? '',
    runtime: 'none',
    server: null,
    spoiler: false,
    section: null,
    dir: filesDir,
    languages: [],
    packages: [],
    expected: null,
    checks: null,
    edit: 'none',
    library: [],
    mark: null,
    todo: null,
    markdownPath,
  };
}

function listFolders(dir, pattern) {
  return fs
    .readdirSync(dir, { withFileTypes: true })
    .filter((entry) => entry.isDirectory() && pattern.test(entry.name))
    .map((entry) => entry.name)
    .sort((a, b) => a.localeCompare(b));
}

// A console step is a program that talks to a host the learner already runs. Its lesson.json names that host step as
// "host", for example "ch15-express-host/06-express-deployment". The host's folder and server settings
// come from that step, so the console step needs no copy of the host. Returns null for a step without a host.
function hostFor(meta, courseRoot) {
  if (typeof meta.host !== 'string' || meta.host === '') return null;
  if (!/^ch\d+[^/\\]*\/\d+[^/\\]*$/.test(meta.host)) throw new Error(`Host "${meta.host}" must name a chapter and a step.`);
  const dir = path.join(courseRoot, ...meta.host.split('/'));
  const hostMeta = readJson(path.join(dir, 'lesson.json'));
  const server = serverSettingsFor(hostMeta);
  if (!server) throw new Error(`Host step ${meta.host} has no server.`);
  const packages = Array.isArray(hostMeta.packages)
    ? hostMeta.packages.filter((p) => p && /^[A-Za-z0-9.]+$/.test(p.name) && /^[A-Za-z0-9.-]+$/.test(p.version))
    : [];
  return { dir, server, packages };
}

// A page step: the learner's code is the script of a web page that a host serves. The page block names the path and the
// address the runner waits for, and the hosts the learner can pick from. Each host has a folder code/<key> in the step,
// with its project and its static/index.html. Returns null for a step without a page.
const PAGE_LANGUAGES = new Set(['csharp', 'python', 'javascript']);
const STEP_REFERENCE = /^ch\d+[^/\\]*\/\d+[^/\\]*$/;

function parseHosts(list) {
  if (!Array.isArray(list) || list.length === 0) throw new Error('A page needs at least one host.');
  return list.map((host) => {
    if (!host || !/^[a-z]+$/.test(host.key ?? '')) throw new Error('A host key must be lowercase letters.');
    if (!PAGE_LANGUAGES.has(host.language)) throw new Error(`Host ${host.key} has an unknown language.`);
    if (typeof host.entry !== 'string' || (host.entry === '' && host.language !== 'csharp')) throw new Error(`Host ${host.key} needs an entry.`);
    return { key: host.key, label: typeof host.label === 'string' ? host.label : host.key, language: host.language, entry: host.entry };
  });
}

// The NuGet packages a step's host project needs, checked the same way as a step's own packages.
function packagesOf(meta) {
  return Array.isArray(meta.packages)
    ? meta.packages.filter((p) => p && /^[A-Za-z0-9.]+$/.test(p.name) && /^[A-Za-z0-9.-]+$/.test(p.version))
    : [];
}

// hostsFrom names another step whose code/ folders are the hosts. A step that only changes the page can share one host.
function pageFor(meta, courseRoot, stepDir) {
  const page = meta && typeof meta.page === 'object' && meta.page !== null ? meta.page : null;
  if (!page) return null;
  if (typeof page.path !== 'string' || !page.path.startsWith('/')) throw new Error('A page path must start with /.');
  if (typeof page.ready !== 'string' || page.ready === '') throw new Error('A page needs a ready address.');
  if (page.openFrom !== undefined && page.openFrom !== 'host' && page.openFrom !== 'file') throw new Error('openFrom must be host or file.');
  const openFrom = page.openFrom === 'file' ? 'file' : 'host';
  if (typeof page.hostsFrom === 'string') {
    if (!STEP_REFERENCE.test(page.hostsFrom)) throw new Error(`hostsFrom "${page.hostsFrom}" must name a chapter and a step.`);
    const codeDir = path.join(courseRoot, ...page.hostsFrom.split('/'));
    const shared = readJson(path.join(codeDir, 'lesson.json'));
    if (!shared || typeof shared.page !== 'object' || shared.page === null) throw new Error(`${page.hostsFrom} has no page block to share.`);
    return { path: page.path, ready: page.ready, hosts: parseHosts(shared.page.hosts), codeDir, packages: packagesOf(shared), openFrom };
  }
  return { path: page.path, ready: page.ready, hosts: parseHosts(page.hosts), codeDir: stepDir, packages: packagesOf(meta), openFrom };
}

// Returns the chapters in folder-name order. Each chapter lists its introduction and its steps.
function loadCatalog(courseRoot) {
  const chapters = [];

  for (const chapterFolder of listFolders(courseRoot, CHAPTER_FOLDER)) {
    const chapterDir = path.join(courseRoot, chapterFolder);
    const introPath = path.join(chapterDir, 'lesson.md');
    if (!fs.existsSync(introPath)) {
      throw new Error(`Chapter ${chapterFolder} has no lesson.md`);
    }

    const introMarkdown = fs.readFileSync(introPath, 'utf8');
    const steps = listFolders(chapterDir, STEP_FOLDER).map((stepFolder) => {
      const stepDir = path.join(chapterDir, stepFolder);
      const meta = readJson(path.join(stepDir, 'lesson.json'));
      return {
        id: `${chapterFolder}/${stepFolder}`,
        kind: 'step',
        title: meta.title,
        minutes: meta.minutes ?? null,
        objective: meta.objective ?? '',
        runtime: meta.runtime ?? 'none',
        server: serverSettingsFor(meta),
        host: hostFor(meta, courseRoot),
        page: pageFor(meta, courseRoot, stepDir),
        spoiler: meta.spoiler === true,
        section: meta.section ?? null,
        dir: stepDir,
        languages: Array.isArray(meta.languages) ? meta.languages : [],
        // NuGet packages the C# project of this step references, as { name, version }. Other languages ignore them.
        packages: Array.isArray(meta.packages)
          ? meta.packages.filter((p) => p && /^[A-Za-z0-9.]+$/.test(p.name) && /^[A-Za-z0-9.-]+$/.test(p.version))
          : [],
        expected: typeof meta.expected === 'string' ? meta.expected : null,
        checks: meta.checks === 'tests' ? 'tests' : null,
        edit: ['main', 'test', 'library', 'none'].includes(meta.edit) ? meta.edit : 'main',
        library: Array.isArray(meta.library) ? meta.library.filter((name) => typeof name === 'string') : [],
        // For a library step: the text to find on the line that is changed, and the comment to put on it in the learner's copy.
        mark: typeof meta.mark === 'string' && meta.mark.length > 0 ? meta.mark : null,
        todo: typeof meta.todo === 'string' && meta.todo.length > 0 ? meta.todo : null,
        markdownPath: path.join(stepDir, 'lesson.md'),
        files: loadFilesLesson(stepDir, `${chapterFolder}/${stepFolder}`),
      };
    });

    chapters.push({
      id: chapterFolder,
      number: Number(chapterFolder.slice(2, 4)),
      title: firstHeading(introMarkdown, chapterFolder),
      introPath,
      steps,
    });
  }

  return chapters;
}

// Flattens the chapters into one list in the order a learner moves through them:
// each chapter's introduction, then its steps, then the next chapter.
function flatten(chapters) {
  const items = [];
  for (const chapter of chapters) {
    items.push({
      id: chapter.id,
      kind: 'chapter',
      title: chapter.title,
      chapterId: chapter.id,
      markdownPath: chapter.introPath,
    });
    for (const step of chapter.steps) {
      items.push({ ...step, chapterId: chapter.id });
      if (step.files) items.push({ ...step.files, chapterId: chapter.id });
    }
  }
  return items;
}

// The sidebar needs chapters with their steps, but not file paths. A chapter's label includes its number once, as in
// "Ch00 - Introduction". The heading already carries the number, so it is removed from the label.
function summarize(chapters) {
  return chapters.map((chapter) => ({
    id: chapter.id,
    title: chapter.title,
    label: `Ch${String(chapter.number).padStart(2, '0')} - ${chapter.title.replace(/^\d+\.\s*/, '')}`,
    steps: chapter.steps.map((step) => ({
      id: step.id,
      title: step.title,
      runtime: step.runtime,
      files: step.files ? { id: step.files.id, title: step.files.title } : null,
    })),
  }));
}

// Returns the items before and after the given id, or null at either end.
function neighbors(items, id) {
  const index = items.findIndex((item) => item.id === id);
  if (index === -1) return { previous: null, next: null };
  return {
    previous: index > 0 ? items[index - 1] : null,
    next: index < items.length - 1 ? items[index + 1] : null,
  };
}

// Reads parts.json from the course root. Returns null when the file is missing, so a course without parts shows a flat list.
function readParts(courseRoot) {
  const file = path.join(courseRoot, 'parts.json');
  if (!fs.existsSync(file)) return null;
  const parsed = readJson(file);
  if (!parsed || !Array.isArray(parsed.parts)) throw new Error('parts.json must have a "parts" list');
  return parsed.parts;
}

// Checks that the parts name each chapter folder exactly once, and that no name is unknown. Every chapter must be in
// a part, so a new chapter is never left out of the menu by accident. Returns the parts, or null when there are none.
function checkParts(parts, chapterIds) {
  if (parts === null) return null;
  const listed = new Set();
  for (const part of parts) {
    if (typeof part.title !== 'string' || !Array.isArray(part.chapters)) {
      throw new TypeError('Each part in parts.json needs a "title" and a "chapters" list');
    }
    for (const id of part.chapters) {
      if (!chapterIds.includes(id)) throw new Error(`parts.json names ${id}, which is not a chapter folder`);
      if (listed.has(id)) throw new Error(`parts.json lists ${id} more than once`);
      listed.add(id);
    }
  }
  const unlisted = chapterIds.filter((id) => !listed.has(id));
  if (unlisted.length > 0) throw new Error(`parts.json does not list ${unlisted.join(', ')}`);
  return parts;
}

// Groups the chapter summaries under their parts, in the order parts.json gives. With no parts, one untitled group holds
// every chapter, and the menu draws them without headings.
function groupByPart(summaries, parts) {
  if (parts === null) return [{ title: null, chapters: summaries }];
  return parts.map((part) => ({
    title: part.title,
    chapters: part.chapters.map((id) => summaries.find((chapter) => chapter.id === id)),
  }));
}

module.exports = { loadCatalog, flatten, summarize, neighbors, readParts, checkParts, groupByPart, pageFor };
