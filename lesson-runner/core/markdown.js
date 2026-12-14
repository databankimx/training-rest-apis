// core/markdown.js
//
// Renders lesson Markdown to HTML. Raw HTML in a lesson is turned off, so a lesson can't inject scripts.
// Four custom fenced blocks are supported:
//
//   ```quiz            one question, with choices marked ○ (wrong) or ◉ (right), each followed by → feedback
//   ```mermaid         a diagram. Mermaid draws it when the lesson is shown; its source is escaped, never run as HTML.
//   ~~~spoiler         a hidden example that the learner can show. A tilde fence lets it hold a code block.
//   ~~~examples        the same example in each course language, shown as tabs. It holds three fenced blocks,
//                      labelled csharp, python, and javascript (this course's languages). Each one is editable and runs in place. Write
//                      ~~~examples source for the block the step's Source pane should show. Without that mark, the
//                      first examples block is used.
//
//   ~~~shadow         code in which the text between {{ghost}} and {{/ghost}} is shown faded, like an editor's
//                      suggestion. The rest is shown normally. Used for completion and inline-edit examples.
//   ~~~paths          a development path. A line @all starts text every reader sees. A line @csharp, @python, or
//                      @javascript starts that language's section, and consecutive language sections show as tabs.
//                      A code fence inside a section can hold any line, including one that starts with @.
// Everything the renderer adds is escaped, and the renderer attaches no inline scripts or handlers,
// because the page's Content Security Policy forbids them.

'use strict';

const MarkdownIt = require('markdown-it');
const { highlightCode } = require('./highlight');

// Private-use characters that mark the start and end of faded text. They pass through the highlighter untouched,
// and are turned into spans afterwards.
const GHOST_START = '\uE000';
const GHOST_END = '\uE001';

const WRONG = '○';
const RIGHT = '◉';
const FEEDBACK = '→';

// The languages a lesson's examples must cover, in tab order. The first one is the default.
// This course teaches C#, Python, and JavaScript. Any other language name is an error, because the course doesn't use it.
const { LANGUAGES, LABELS } = require('./layout');

// Splits a quiz block into its question and choices. A choice line starts with ○ or ◉. The line
// after it, if it starts with →, is the feedback for that choice.
function parseQuiz(source) {
  const lines = source.split('\n').map((line) => line.trimEnd());
  const questionLines = [];
  const choices = [];
  let current = null;

  for (const line of lines) {
    const trimmed = line.trim();
    if (trimmed === '') continue;

    if (trimmed.startsWith(WRONG) || trimmed.startsWith(RIGHT)) {
      current = {
        text: trimmed.slice(1).trim(),
        correct: trimmed.startsWith(RIGHT),
        feedback: '',
      };
      choices.push(current);
    } else if (trimmed.startsWith(FEEDBACK)) {
      if (current) current.feedback = trimmed.slice(1).trim();
    } else if (choices.length === 0) {
      questionLines.push(trimmed);
    }
  }

  const errors = [];
  const correctCount = choices.filter((choice) => choice.correct).length;
  if (choices.length < 2) errors.push('a quiz needs at least two choices');
  if (correctCount !== 1) errors.push(`a quiz needs exactly one correct choice, found ${correctCount}`);

  return { question: questionLines.join(' '), choices, errors };
}

// Reads the three fenced blocks inside an examples block. The result maps each language to its code.
function parseExamples(source) {
  const variants = {};
  const pattern = /```([A-Za-z]+)\n([\s\S]*?)```/g;
  let match;
  while ((match = pattern.exec(source)) !== null) {
    variants[match[1]] = match[2];
  }
  return variants;
}

// The text an examples block holds outside its code fences. A block that leaves out a language must give its reason here.
function examplesNote(source) {
  return source.replace(/```[A-Za-z]+\n[\s\S]*?```/g, '').trim();
}

// Returns the problems with an examples block. A block may leave out languages, but only with a note that says why, and
// a language the course doesn't use is always an error.
function examplesErrors(source) {
  const variants = parseExamples(source);
  const missing = LANGUAGES.filter((language) => !(language in variants));
  const unknown = Object.keys(variants).filter((language) => !LANGUAGES.includes(language));
  const errors = [];
  if (Object.keys(variants).length === 0) errors.push('no code blocks');
  if (missing.length > 0 && examplesNote(source) === '') {
    errors.push(`missing ${missing.map((language) => LABELS[language]).join(', ')}, and no note says why`);
  }
  if (unknown.length > 0) errors.push(`unknown language ${unknown.join(', ')}`);
  return errors;
}

// A diagram keeps its source twice: as the text the page shows until Mermaid draws it, and as data-source, so a theme
// change can draw it again. Both copies are escaped.
function renderDiagram(md, source) {
  const escape = md.utils.escapeHtml;
  return `<div class="diagram" data-diagram><pre class="mermaid" data-source="${escape(source)}">${escape(source)}</pre></div>\n`;
}

let quizCounter = 0;

function renderQuiz(md, source) {
  const quiz = parseQuiz(source);
  const escape = md.utils.escapeHtml;
  const name = `quiz-${++quizCounter}`;

  if (quiz.errors.length > 0) {
    return `<div class="quiz quiz-error">${escape(`Quiz error: ${quiz.errors.join('; ')}.`)}</div>\n`;
  }

  const choices = quiz.choices
    .map(
      (choice) =>
        `<div class="quiz-choice" data-correct="${choice.correct ? 'true' : 'false'}">` +
        `<label><input type="radio" name="${name}"> <span>${escape(choice.text)}</span></label>` +
        `<div class="quiz-explain" hidden>${escape(choice.feedback)}</div>` +
        `</div>`,
    )
    .join('\n');

  return (
    `<div class="quiz" data-quiz>\n` +
    `<div class="quiz-question"><p>${escape(quiz.question)}</p></div>\n` +
    `<div class="quiz-choices">\n${choices}\n</div>\n` +
    `<div class="quiz-status" aria-live="polite"></div>\n` +
    `</div>\n`
  );
}

function renderSpoiler(md, source, env) {
  const body = md.render(source, env);
  return (
    `<div class="spoiler-example" data-spoiler>\n` +
    `<button type="button" class="spoiler-toggle" aria-expanded="false">Show example (spoiler)</button>\n` +
    `<div class="spoiler-body" hidden>\n${body}</div>\n` +
    `</div>\n`
  );
}

// The examples block shows one tab per language. The page shows the tab the learner chose, and it remembers the
// choice for every lesson.
function renderExamples(md, source, options = {}) {
  const escape = md.utils.escapeHtml;
  const errors = examplesErrors(source);
  if (errors.length > 0) {
    return `<div class="quiz quiz-error">${escape(`Example error: ${errors.join('; ')}.`)}</div>\n`;
  }

  const variants = parseExamples(source);
  // Only the languages the block has get a tab and a pane. A missing language is explained by the note above the tabs.
  const shown = LANGUAGES.filter((language) => language in variants);
  const note = examplesNote(source);
  const noteHtml = note ? `<p class="examples-note">${escape(note)}</p>\n` : '';
  const tabs = shown.map(
    (language) =>
      `<button type="button" class="language-tab" data-language="${language}">${escape(LABELS[language])}</button>`,
  ).join('');
  const panes = shown.map((language) => {
    const code = variants[language];
    // A sample is editable and runnable in place. The renderer adds the editor over this block. Code with a ghost marker
    // is a read-only suggestion example, so it keeps the faded-text rendering.
    const body = options.readonly
      ? `<pre class="example-readonly"><code class="language-${language}">${highlightCode(code.replace(/\n$/, ''), language)}</code></pre>\n`
      : code.includes('{{ghost}}')
      ? renderShadow(md, code, language)
      : `<div class="sample" data-sample data-language="${language}">\n` +
        `<pre><code class="language-${language}">${escape(code.replace(/\n$/, ''))}</code></pre>\n</div>\n`;
    return `<div class="example-pane" data-language="${language}" hidden>\n${body}</div>`;
  }).join('\n');

  return `<div class="examples" data-examples>\n${noteHtml}<div class="language-tabs">${tabs}</div>\n${panes}\n</div>\n`;
}

// Turns the private marker characters into faded spans. The highlighter's output is tags with text between them, so
// the text is split on the tags and each faded piece is wrapped inside a single run of text. A span never crosses a
// tag, so the HTML always stays balanced.
function fadeGhostText(html) {
  const parts = html.split(/(<[^>]+>)/);
  let ghost = false;
  let out = '';
  parts.forEach((part, index) => {
    if (index % 2 === 1) {
      out += part;
      return;
    }
    for (const piece of part.split(/(\uE000|\uE001)/)) {
      if (piece === GHOST_START) {
        ghost = true;
      } else if (piece === GHOST_END) {
        ghost = false;
      } else if (piece !== '') {
        out += ghost ? `<span class="ghost">${piece}</span>` : piece;
      }
    }
  });
  return out;
}

// A shadow block: the typed code is normal, and the suggestion is faded. With a language, the code is colored, and the
// faded parts keep their colors.
function renderShadow(md, source, language) {
  const marked = source.replace(/\{\{ghost\}\}/g, GHOST_START).replace(/\{\{\/ghost\}\}/g, GHOST_END);
  const body = language ? highlightCode(marked, language) : md.utils.escapeHtml(marked);
  return `<pre class="shadow"><code>${fadeGhostText(body)}</code></pre>\n`;
}

// The words after "examples" on a fence. "source" marks the block for the Source pane. "readonly" shows the tabs without an
// editor or a Run button, for code the learner reads and does not run, such as a test file. Null for any other fence.
function examplesInfo(info) {
  const words = info.split(/\s+/).filter(Boolean);
  if (words[0] !== 'examples') return null;
  const flags = words.slice(1);
  if (!flags.every((word) => word === 'source' || word === 'readonly')) return null;
  return { source: flags.includes('source'), readonly: flags.includes('readonly') };
}

// A ~~~paths block is split into sections. A marker line starts a section, unless it sits inside a code fence, so a sample
// that contains a line beginning with @ doesn't break the block.
const PATH_MARKER = /^@([A-Za-z]+)\s*$/;

function splitPaths(source) {
  const leading = [];
  const sections = [];
  let current = null;
  let inCode = false;
  for (const line of source.split('\n')) {
    if (/^\s*```/.test(line)) inCode = !inCode;
    const match = inCode ? null : PATH_MARKER.exec(line);
    if (match) {
      current = { kind: match[1], lines: [] };
      sections.push(current);
    } else if (current) {
      current.lines.push(line);
    } else if (line.trim() !== '') {
      leading.push(line.trim());
    }
  }
  return { leading, sections };
}

// Groups the sections into shared text and tab groups, and lists every problem with the block. A tab group is a run of
// language sections between two @all sections. Each group must give every course language exactly once.
function analysePaths(source) {
  const { leading, sections } = splitPaths(source);
  const errors = [];
  const blocks = [];
  if (leading.length > 0) errors.push('text comes before the first @ marker');
  if (sections.length === 0) errors.push('no @ markers');

  let group = null;
  const closeGroup = () => {
    if (!group) return;
    const missing = LANGUAGES.filter((language) => !(language in group.variants));
    if (missing.length > 0) errors.push(`a tab group is missing ${missing.map((language) => LABELS[language]).join(', ')}`);
    blocks.push({ type: 'tabs', variants: group.variants });
    group = null;
  };

  for (const section of sections) {
    const text = section.lines.join('\n').trim();
    if (section.kind === 'all') {
      closeGroup();
      if (text === '') errors.push('an @all section is empty');
      blocks.push({ type: 'all', text });
    } else if (LANGUAGES.includes(section.kind)) {
      if (text === '') errors.push(`the @${section.kind} section is empty`);
      if (!group) group = { variants: {} };
      if (section.kind in group.variants) errors.push(`@${section.kind} appears twice in one tab group`);
      group.variants[section.kind] = text;
    } else {
      errors.push(`unknown marker @${section.kind}`);
    }
  }
  closeGroup();
  return { blocks, errors };
}

// The problems with a ~~~paths block, or an empty list when the block is valid.
function pathsErrors(source) {
  return analysePaths(source).errors;
}

// Renders a ~~~paths block. Shared text renders in place. Each tab group becomes an examples block, so the language
// tabs and the remembered choice work the same way they do for ~~~examples.
function renderPaths(md, source, env) {
  const escape = md.utils.escapeHtml;
  const { blocks, errors } = analysePaths(source);
  if (errors.length > 0) {
    return `<div class="quiz quiz-error">${escape(`Path error: ${errors.join('; ')}.`)}</div>\n`;
  }
  return blocks.map((block) => {
    if (block.type === 'all') return md.render(block.text, env);
    const shown = LANGUAGES.filter((language) => language in block.variants);
    const tabs = shown.map(
      (language) =>
        `<button type="button" class="language-tab" data-language="${language}">${escape(LABELS[language])}</button>`,
    ).join('');
    const panes = shown.map(
      (language) =>
        `<div class="example-pane" data-language="${language}" hidden>\n${md.render(block.variants[language], env)}</div>`,
    ).join('\n');
    return `<div class="examples" data-examples>\n<div class="language-tabs">${tabs}</div>\n${panes}\n</div>\n`;
  }).join('');
}

function createRenderer(options = {}) {
  const md = new MarkdownIt({ html: false, linkify: true, typographer: false, highlight: options.highlight || null });
  const defaultFence = md.renderer.rules.fence;

  md.renderer.rules.fence = (tokens, index, options, env, self) => {
    const token = tokens[index];
    const info = (token.info || '').trim();
    if (info === 'quiz') return renderQuiz(md, token.content);
    if (info === 'mermaid') return renderDiagram(md, token.content);
    if (info === 'spoiler') return renderSpoiler(md, token.content, env);
    const examples = examplesInfo(info);
    if (examples) return renderExamples(md, token.content, examples);
    if (info === 'shadow') return renderShadow(md, token.content);
    if (info === 'paths') return renderPaths(md, token.content, env);
    return defaultFence(tokens, index, options, env, self);
  };

  // An image is read from the lesson's own folder, through env.resolveImage, and sent as a data URI. A missing or refused
  // image shows its path as text, so a broken reference is visible rather than silently blank.
  md.renderer.rules.image = (tokens, index, options, env) => {
    const token = tokens[index];
    const src = token.attrGet('src') || '';
    const uri = env && typeof env.resolveImage === 'function' ? env.resolveImage(src) : null;
    if (!uri) return `<span class="missing-image">${md.utils.escapeHtml(`Image not found: ${src}`)}</span>`;
    return `<img src="${uri}" alt="${md.utils.escapeHtml(token.content || '')}">`;
  };

  return md;
}

module.exports = { createRenderer, parseQuiz, parseExamples, examplesErrors, pathsErrors, analysePaths, LANGUAGES };

module.exports.examplesInfo = examplesInfo;
