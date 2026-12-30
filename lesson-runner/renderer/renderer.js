// renderer/renderer.js
//
// The window's UI. It builds the chapter and lesson lists, shows the Lesson and Source tabs, handles quiz answers
// and spoiler examples, runs code, gates the solutions, opens links in the browser, and moves between lessons with
// the Next and Previous buttons and the keyboard. It talks to the main process only through window.runner
// (see preload.js). This is a classic script: the page's Content Security Policy allows scripts from 'self' only.

(function () {
  'use strict';

  const params = new URLSearchParams(window.location.search);
  const isPopout = params.get('mode') === 'lesson';
  const startLesson = params.get('lesson');
  const LANGUAGES = ['csharp', 'python', 'javascript'];
  const LABELS = { csharp: 'C#', python: 'Python', javascript: 'JavaScript' };
  // The file extension for each language's main file: main.cs, main.py, and main.js.
  const EXTENSIONS = { csharp: 'cs', python: 'py', javascript: 'js' };

  const ui = {
    chapters: document.getElementById('chapters'),
    lessons: document.getElementById('lessons'),
    title: document.getElementById('title'),
    lesson: document.getElementById('lesson'),
    source: document.getElementById('source'),
    sourceLanguages: document.getElementById('source-languages'),
    sourceFiles: document.getElementById('source-files'),
    requestPanel: document.getElementById('request-panel'),
    fileSelect: document.getElementById('file-select'),
    promptView: document.getElementById('prompt-view'),
    editor: document.getElementById('editor'),
    highlight: document.getElementById('highlight'),
    gutter: document.getElementById('gutter'),
    solutionGutter: document.getElementById('solution-gutter'),
    solutions: document.getElementById('solutions'),
    solutionCode: document.getElementById('solution-code'),
    solutionReasoning: document.getElementById('solution-reasoning'),
    solutionChanges: document.getElementById('solution-changes'),
    solutionsToggle: document.getElementById('solutions-toggle'),
    resetSource: document.getElementById('reset-source'),
    modified: document.getElementById('modified'),
    noCode: document.getElementById('no-code'),
    noToolchain: document.getElementById('no-toolchain'),
    output: document.getElementById('output'),
    run: document.getElementById('run'),
    pageHost: document.getElementById('page-host'),
    stopRun: document.getElementById('stop-run'),
    check: document.getElementById('check'),
    previous: document.getElementById('previous'),
    previousHint: document.getElementById('previous-hint'),
    next: document.getElementById('next'),
    nextHint: document.getElementById('next-hint'),
    theme: document.getElementById('theme'),
    toast: document.getElementById('toast'),
    redock: document.getElementById('redock'),
  };

  const state = {
    catalog: [],
    // The menu's parts, each with its chapters, and the one part that is open. Only one part is open at a time.
    parts: [],
    openPart: null,
    current: null,
    chapterId: null,
    previous: null,
    next: null,
    popoutOpen: false,
    lessonSize: 14,
    toolchains: null,
    // The code step on screen: its languages, the starter and any edits in each, the active language, and the
    // solution gate. Edits last only while the learner is on the step, as the design says.
    code: null,
    running: false,
    // The output element a run writes to. A sample sets its own; the main Run and Check clear it, so they write to the pane.
    activeOutput: null,
  };
  const scrollPositions = new Map();
  // True while saved answers are being put back, so restoring them doesn't save them again.
  let restoring = false;

  // ---- Glyphs, theme, and zoom ----

  function setupGlyphs() {
    document.getElementById('moon').innerHTML = window.icon('moon', 16);
    document.getElementById('sun').innerHTML = window.icon('sun', 16);
    document.getElementById('copy-output').innerHTML = window.icon('copy');
    document.getElementById('clear').innerHTML = window.icon('clear');
    document.getElementById('copy-source').innerHTML = window.icon('copy');
    document.getElementById('popout').innerHTML = window.icon('popout');
    document.getElementById('popout-copy').innerHTML = window.icon('copy');
    document.getElementById('popout-dock').innerHTML = window.icon('dock');
    document.getElementById('previous-icon').innerHTML = window.icon('triangle-left', 16);
    document.getElementById('next-icon').innerHTML = window.icon('triangle-right', 16);
    document.getElementById('run-icon').innerHTML = window.icon('triangle-right', 12);
  }

  function applyTheme(light) {
    document.body.classList.toggle('light', light);
    ui.theme.checked = light;
    localStorage.setItem('theme', light ? 'light' : 'dark');
    if (ui.lesson) renderDiagrams().catch(reportFailure);
  }

  function setupTheme() {
    applyTheme(localStorage.getItem('theme') === 'light');
    ui.theme.addEventListener('change', () => {
      applyTheme(ui.theme.checked);
      window.runner.setTheme(ui.theme.checked);
    });
    // Another window, such as the pop-out, changed the mode: follow it.
    window.runner.onThemeChange((light) => applyTheme(light));
  }

  // Ctrl with the mouse wheel changes the lesson's text size. The page itself never zooms.
  function setupZoom() {
    document.addEventListener(
      'wheel',
      (event) => {
        if (!event.ctrlKey) return;
        event.preventDefault();
        if (!ui.lesson.contains(event.target)) return;
        state.lessonSize = Math.min(28, Math.max(10, state.lessonSize + (event.deltaY < 0 ? 1 : -1)));
        document.documentElement.style.setProperty('--lesson-size', `${state.lessonSize}px`);
      },
      { passive: false },
    );
  }

  // ---- Messages ----

  function showToast(message) {
    ui.toast.textContent = message;
    ui.toast.classList.remove('hidden');
    window.clearTimeout(showToast.timer);
    showToast.timer = window.setTimeout(() => ui.toast.classList.add('hidden'), 2500);
  }

  function appendOutput(text, className) {
    const target = state.activeOutput || ui.output;
    const span = document.createElement('span');
    if (className) span.className = className;
    span.textContent = text;
    target.append(span);
    target.scrollTop = target.scrollHeight;
  }

  // Shows a tick in place of a copy glyph for a moment, so the learner knows the copy worked.
  function copyText(text, button) {
    navigator.clipboard.writeText(text).catch(() => showToast('The text could not be copied.'));
    if (!button) return;
    const original = button.innerHTML;
    button.innerHTML = window.icon('checkmark');
    window.setTimeout(() => {
      button.innerHTML = original;
    }, 1200);
  }

  // ---- Languages: one choice, shared by the examples in the lesson and the tabs in the source ----

  function currentLanguage() {
    const saved = localStorage.getItem('language');
    return LANGUAGES.includes(saved) ? saved : 'csharp';
  }

  function chooseLanguage(language) {
    localStorage.setItem('language', language);
  }

  // Shows the chosen language's example in every examples block on the page. A block that lacks that language shows its
  // first available one, so a Python-only example still shows something when C# is chosen.
  function applyLanguage(language) {
    for (const block of ui.lesson.querySelectorAll('[data-examples]')) {
      const panes = Array.from(block.querySelectorAll('.example-pane'));
      const available = panes.map((pane) => pane.dataset.language);
      const shown = available.includes(language) ? language : available[0];
      for (const tab of block.querySelectorAll('.language-tab')) {
        tab.classList.toggle('active', tab.dataset.language === shown);
      }
      for (const pane of panes) {
        pane.hidden = pane.dataset.language !== shown;
      }
    }
  }

  // ---- Tabs ----

  // Steps without code open on the Lesson tab. A code step opens on the Source tab.
  function showTab(name) {
    for (const button of document.querySelectorAll('.tab')) {
      button.classList.toggle('active', button.dataset.tab === name);
    }
    if (name === 'lesson' && state.current) {
      ui.lesson.scrollTop = scrollPositions.get(state.current.id) || 0;
    }
    refreshPaneVisibility();
  }

  // While the lesson is open in its own window, the Lesson tab shows a Re-dock panel. The Source tab stays usable.
  function refreshPaneVisibility() {
    const tab = activeTab();
    const redock = !isPopout && state.popoutOpen && tab === 'lesson';
    ui.redock.classList.toggle('hidden', !redock);
    ui.lesson.classList.toggle('hidden', redock || tab !== 'lesson');
    ui.source.classList.toggle('hidden', tab !== 'source');
  }

  function activeTab() {
    const active = document.querySelector('.tab.active');
    return active && active.dataset.tab === 'lesson' ? 'lesson' : 'source';
  }

  function setupTabs() {
    for (const button of document.querySelectorAll('.tab')) {
      button.addEventListener('click', () => showTab(button.dataset.tab));
    }
  }

  // ---- Source: the code of a step, with language tabs, an editor, Run, and the solution gate ----

  // Loads the toolchains once. A language whose tools are missing gets no tab.
  async function loadToolchains() {
    if (state.toolchains !== null) return;
    try {
      state.toolchains = await window.runner.toolchains();
    } catch (error) {
      state.toolchains = {};
      showToast(`The installed languages could not be checked: ${error.message}`);
    }
  }

  // Colors the editor's text. Each call supersedes the one before, so a slow result can't overwrite a newer one.
  let highlightSeq = 0;

  // One line number per line of text, from 1 to the last line.
  function lineNumbers(text) {
    return Array.from({ length: text.split('\n').length }, (_item, index) => String(index + 1)).join('\n');
  }

  async function refreshHighlight() {
    const code = state.code;
    // The prompt is shown rendered and read-only, so only the main file is colored.
    const language = code === null ? null : code.file === 'prompt' ? null : code.active;
    ui.gutter.textContent = language === null ? '' : lineNumbers(ui.editor.value);
    if (language === null) {
      ui.highlight.innerHTML = '';
      return;
    }
    const seq = ++highlightSeq;
    try {
      const html = await window.runner.highlight(ui.editor.value, language);
      if (seq === highlightSeq) {
        ui.highlight.innerHTML = html + '\n';
        syncHighlightScroll();
      }
    } catch {
      // Without coloring the text is still shown, so a failed highlight is not reported.
    }
  }

  // The coloring layer follows the editor's scroll position, so the two line up.
  function syncHighlightScroll() {
    ui.highlight.scrollTop = ui.editor.scrollTop;
    ui.highlight.scrollLeft = ui.editor.scrollLeft;
    ui.gutter.scrollTop = ui.editor.scrollTop;
  }

  // Shows the read-only solution for the active language, colored the same way.
  async function showSolution(code) {
    const text = code.active && code.solutions ? (code.solutions[code.active] ?? '') : '';
    showSolutionChanges(code.solutionChanges?.[code.active] ?? []);
    ui.solutionGutter.textContent = lineNumbers(text);
    const seq = ++highlightSeq;
    try {
      const html = await window.runner.highlight(text, code.active || '');
      if (seq === highlightSeq) ui.solutionCode.innerHTML = html;
    } catch {
      ui.solutionCode.textContent = text;
    }
  }

  // The file drop-down: the step's main file for the active language, and prompt.md when the step has one.
  function renderFileSelect() {
    const code = state.code;
    if (code === null) {
      ui.fileSelect.hidden = true;
      return;
    }
    if (code.server) {
      renderServerFileSelect(code);
      return;
    }
    const ext = code.active ? EXTENSIONS[code.active] : 'txt';
    const editedName = code.edit === 'test' ? `test.${ext}` : code.edit === 'library' ? (code.libraryFileNames?.[code.active] ?? `${code.libraryName}.${ext}`) : `main.${ext}`;
    const options = code.edit === 'none' ? [['code', `${editedName} (read-only)`]] : [['code', editedName]];
    if (code.prompt !== null) options.push(['prompt', 'prompt.md']);
    if (code.tests !== null) options.push(['tests', code.active ? `test.${EXTENSIONS[code.active]} (read-only)` : 'test file (read-only)']);
    const libraryNames = code.active && code.library ? Object.keys(code.library[code.active] ?? {}) : [];
    for (const name of libraryNames) options.push([`library:${name}`, `${name}.${EXTENSIONS[code.active]} (library, read-only)`]);
    ui.fileSelect.replaceChildren(
      ...options.map(([value, label]) => {
        const option = document.createElement('option');
        option.value = value;
        option.textContent = label;
        option.selected = value === code.file;
        return option;
      }),
    );
    ui.fileSelect.hidden = options.length < 2;
  }

  // The read-only views: a step's test file, and the library files it lists. The learner reads them and does not edit.
  function isReadOnlyView(code) {
    return code.file === 'tests' || code.file.startsWith('library:') || (code.edit === 'none' && code.file === 'code');
  }

  function readOnlyText(code) {
    if (code.file === 'code') return code.edits[code.active] ?? '';
    if (code.file === 'tests') return code.tests?.[code.active] ?? '';
    const name = code.file.slice('library:'.length);
    return code.library?.[code.active]?.[name] ?? '';
  }

  // The text under edit is kept per file: the main file for each language, and prompt.md.
  function editKey() {
    const code = state.code;
    if (code === null) return null;
    if (isReadOnlyView(code)) return null;
    return code.file === 'prompt' ? 'prompt' : code.active;
  }

  function saveEditorText() {
    // A project file is read only, so there is nothing to keep from the editor.
    if (state.code !== null && state.code.server) return;
    const key = editKey();
    if (state.code !== null && key !== null && !ui.editor.hidden) state.code.edits[key] = ui.editor.value;
  }

  // Moves between main.* and prompt.md. Viewing the prompt closes the solutions, which belong to the main file.
  // Lists what the solution changes from the starter, above the solution. An empty list hides the note.
  function showSolutionChanges(changes) {
    ui.solutionChanges.replaceChildren();
    ui.solutionChanges.hidden = changes.length === 0;
    if (changes.length === 0) return;
    const heading = document.createElement('div');
    heading.textContent = `The solution changes ${changes.length === 1 ? 'one place' : `${changes.length} places`} from the starter:`;
    ui.solutionChanges.append(heading);
    for (const change of changes) {
      const label = document.createElement('div');
      label.textContent = `Line ${change.line}`;
      ui.solutionChanges.append(label);
      // A minus sign marks a starter line the solution replaces, and a plus sign marks a line the solution adds.
      const lines = [
        ...(change.before ? change.before.split('\n').map((line) => `- ${line}`) : []),
        ...(change.after ? change.after.split('\n').map((line) => `+ ${line}`) : []),
      ];
      const block = document.createElement('pre');
      block.textContent = lines.join('\n');
      ui.solutionChanges.append(block);
    }
  }

  // Choosing a file closes the solutions, so the choice shows. Choosing the file that is already open closes them too.
  function selectFile(file) {
    const code = state.code;
    if (code === null || (code.file === file && !code.solutionsOpen)) return;
    saveEditorText();
    code.solutionsOpen = false;
    code.file = file;
    renderFileSelect();
    renderSourceTabs();
    showCode();
  }

  function canRun(language) {
    return Boolean(state.toolchains && state.toolchains[language] && state.toolchains[language].available);
  }

  function setRunButtonsVisible(visible) {
    ui.run.hidden = !visible;
    ui.stopRun.hidden = !visible;
    ui.check.hidden = !visible;
  }

  // Sets up the Source tab for a lesson. A step without code shows a note, and a code step shows its editor.
  async function renderSource(lesson) {
    // Another lesson's server keeps running only while its page is open. Leaving the lesson stops it.
    if (state.serverRunning && state.code !== null && state.code.id !== lesson.id) {
      window.runner.stopServer().catch(() => {});
      state.serverRunning = false;
    }
    const hasCode = lesson.languages.length > 0;
    // A page step runs its learner's code in a page, on the host the learner picks.
    state.page = lesson.page ?? null;
    ui.pageHost.hidden = state.page === null;
    ui.pageHost.replaceChildren(...(state.page ? state.page.hosts.map((host) => new Option(host.label, host.key)) : []));
    ui.noCode.hidden = hasCode;
    ui.noToolchain.hidden = true;
    ui.sourceLanguages.replaceChildren();
    ui.sourceFiles.replaceChildren(...(lesson.dataFiles && lesson.dataFiles.length > 0 ? [dataFileControl(lesson.dataFiles)] : []));
    ui.requestPanel.hidden = true;
    ui.solutionsToggle.hidden = !lesson.gated;
    ui.resetSource.hidden = !hasCode;
    ui.modified.hidden = true;
    setRunButtonsVisible(hasCode);
    // Check applies only to a step with an expected output, which is homework. Other code steps get Run alone.
    ui.check.hidden = !(lesson.expected || lesson.isTest || lesson.serverTests);
    ui.check.textContent = lesson.serverTests ? 'Test' : 'Check';
    // A test step's Run button runs the tests, so it says so.
    ui.run.querySelector('span:last-child').textContent = lesson.server ? 'Start server' : lesson.isTest ? 'Test' : 'Run';
    ui.editor.hidden = true;
    ui.promptView.hidden = true;
    ui.solutions.hidden = true;
    if (!hasCode) {
      state.code = null;
      renderFileSelect();
      ui.noCode.textContent = 'This step has no source code.';
      return;
    }

    const edits = {};
    for (const language of lesson.languages) {
      edits[language] = normalizeLineEndings(lesson.starters[language] ?? '');
    }
    if (lesson.prompt !== null) edits.prompt = lesson.prompt;
    state.code = {
      id: lesson.id,
      file: lesson.edit === 'none' && lesson.testFiles ? 'tests' : 'code',
      prompt: lesson.prompt,
      languages: lesson.languages,
      starters: lesson.starters,
      edits,
      active: null,
      solutionsRevealed: lesson.solutionsRevealed,
      gated: lesson.gated,
      solutions: null,
      solutionsOpen: false,
      tests: lesson.testFiles ?? null,
      library: lesson.libraryFiles ?? null,
      edit: lesson.edit,
      libraryName: lesson.libraryName,
      libraryFileNames: lesson.libraryFileNames,
      server: lesson.server ?? null,
      projectFiles: {},
      projectText: {},
    };
    ui.noCode.textContent = lesson.edit === 'none' ? 'Nothing to edit in this step. Run and Check execute the tests as they are.' : '';
    ui.noCode.hidden = lesson.edit !== 'none';
    if (lesson.server) {
      for (const language of lesson.languages) {
        state.code.projectFiles[language] = await window.runner.listProjectFiles(lesson.id, language);
      }
    }
    renderRequestPanel(lesson);
    renderFileSelect();

    await loadToolchains();
    // The lesson may have changed while the toolchains were being checked, so the step is checked again first.
    if (state.code === null || state.code.id !== lesson.id) return;
    renderSourceTabs();
    showCode();
  }

  // The language tabs. Normally only languages that can run here get a tab. Once the solutions are open, all of
  // the step's languages get a tab, so every sample can be read.
  function renderSourceTabs() {
    const code = state.code;
    if (code === null) return;
    const choices = code.languages.filter((language) => code.solutionsOpen || canRun(language));
    // The language tabs choose the main file, so they're hidden while the prompt is showing.
    ui.sourceLanguages.hidden = code.file === 'prompt';
    if (code.file === 'prompt') {
      ui.noToolchain.hidden = true;
      return;
    }

    ui.sourceLanguages.replaceChildren(
      ...choices.map((language) => {
        const tab = document.createElement('button');
        tab.type = 'button';
        tab.className = 'language-tab';
        tab.dataset.language = language;
        tab.textContent = LABELS[language];
        tab.addEventListener('click', () => selectLanguage(language));
        return tab;
      }),
    );

    if (choices.length === 0) {
      ui.noToolchain.textContent =
        'None of this step\'s languages can run on this computer. Install the tools for one of them, then open the step again.';
      ui.noToolchain.hidden = false;
      code.active = null;
      return;
    }
    ui.noToolchain.hidden = true;
    const preferred = currentLanguage();
    // Keep the language being edited. Only choose a default when there isn't one yet, or it's no longer available.
    if (!choices.includes(code.active)) code.active = choices.includes(preferred) ? preferred : choices[0];
    // The file menu names files after the active language, so it is rebuilt once that language is settled.
    renderFileSelect();
    for (const tab of ui.sourceLanguages.querySelectorAll('.language-tab')) {
      tab.classList.toggle('active', tab.dataset.language === code.active);
    }
  }

  // Shows either the editor for the active language, or the read-only solutions once they are open.
  function showCode() {
    const code = state.code;
    if (code === null) return;
    if (code.server) {
      showServerCode(code).catch(reportFailure);
      return;
    }
    ui.solutionsToggle.textContent = code.solutionsOpen
      ? 'Hide solutions'
      : code.solutionsRevealed
        ? 'Show solutions'
        : 'Show solutions (spoiler)';
    ui.solutionsToggle.setAttribute('aria-expanded', String(code.solutionsOpen));

    if (code.solutionsOpen && code.file !== 'prompt') {
      ui.editor.hidden = true;
      ui.solutions.hidden = false;
      showSolution(code).catch(reportFailure);
      ui.promptView.hidden = true;
      ui.modified.hidden = true;
      ui.resetSource.disabled = true;
      setRunEnabled(code.active !== null && !state.running);
      return;
    }

    ui.solutions.hidden = true;
    ui.resetSource.disabled = false;
    const onPrompt = code.file === 'prompt';
    const onReadOnly = isReadOnlyView(code);
    ui.promptView.hidden = !onPrompt;
    ui.promptView.innerHTML = onPrompt ? code.prompt : '';
    ui.editor.hidden = onPrompt || code.active === null || (code.edit === 'none' && !onReadOnly);
    ui.editor.readOnly = onReadOnly;
    ui.editor.value = onPrompt ? '' : onReadOnly ? readOnlyText(code) : code.active ? code.edits[code.active] : '';
    ui.resetSource.hidden = onPrompt || onReadOnly || code.edit === 'none';
    updateDirty();
    refreshHighlight().catch(reportFailure);
    setRunEnabled(code.active !== null && !state.running);
  }

  function selectLanguage(language) {
    const code = state.code;
    if (code === null) return;
    // A server belongs to one language. Switching languages stops it, and clears the output and the last request's answer.
    if (code.server && language !== code.active) {
      if (state.running || state.serverRunning) {
        window.runner.stopRun().catch(() => {});
        state.serverRunning = false;
        state.testing = false;
        setRunning(false);
      }
      ui.output.textContent = '';
      state.activeOutput = null;
      // The dialog's answer is cleared, so it doesn't show the other language's result.
      for (const answer of ui.requestPanel.querySelectorAll('.request-answer')) answer.textContent = '';
    }
    // Keep the edits made to the language being left.
    if (code.active !== null && !ui.editor.hidden && !isReadOnlyView(code)) code.edits[code.active] = ui.editor.value;
    chooseLanguage(language);
    applyLanguage(language);
    code.active = language;
    renderSourceTabs();
    showCode();
  }

  // Line endings are compared as LF, because a text area always stores LF. A starter read from a CRLF file would
  // otherwise look modified as soon as it is shown.
  function normalizeLineEndings(text) {
    return text.replace(/\r\n?/g, '\n');
  }

  // The file under edit differs from the step's starter. The prompt is never edited, so it is never modified.
  function isDirty() {
    const code = state.code;
    if (code === null || code.file === 'prompt' || isReadOnlyView(code) || code.edit === 'none' || code.active === null) return false;
    const text = ui.editor.hidden ? code.edits[code.active] : ui.editor.value;
    return normalizeLineEndings(text) !== normalizeLineEndings(code.starters[code.active] ?? '');
  }

  // Shows the "modified" indicator and enables Reset only while the file differs from its starter.
  function updateDirty() {
    const dirty = isDirty();
    ui.modified.hidden = !dirty;
    ui.resetSource.disabled = !dirty || (state.code !== null && state.code.solutionsOpen);
  }

  function setRunEnabled(enabled) {
    ui.run.disabled = !enabled;
    ui.check.disabled = !enabled;
  }

  // The solution gate. The first press asks the main process for the solutions, which also keeps the gate open for
  // later visits. After that, the button hides and shows the solutions.
  async function toggleSolutions() {
    const code = state.code;
    if (code === null || !code.gated) return;
    if (!code.solutionsOpen && code.solutions === null) {
      try {
        const result = await window.runner.revealSolutions(code.id);
        code.solutions = result.code;
        code.solutionChanges = result.changes;
        code.prompt = result.prompt;
        code.solutionsRevealed = true;
      } catch (error) {
        showToast(error.message);
        return;
      }
    }
    if (!code.solutionsOpen) code.file = 'code';
    code.solutionsOpen = !code.solutionsOpen;
    renderFileSelect();
    renderSourceTabs();
    showCode();
  }

  function setupSource() {
    ui.editor.addEventListener('input', () => {
      saveEditorText();
      refreshHighlight().catch(reportFailure);
      updateDirty();
    });
    ui.editor.addEventListener('scroll', syncHighlightScroll);
    ui.resetSource.addEventListener('click', () => {
      const code = state.code;
      if (code === null) return;
      const key = editKey();
      if (key === null || key === 'prompt') return;
      code.edits[key] = normalizeLineEndings(code.starters[key] ?? '');
      ui.editor.value = code.edits[key];
      refreshHighlight().catch(reportFailure);
      updateDirty();
    });
    ui.fileSelect.addEventListener('change', () => selectFile(ui.fileSelect.value));
    ui.solutionsToggle.addEventListener('click', () => {
      toggleSolutions().catch(reportFailure);
    });
    ui.run.addEventListener('click', () => {
      runCode().catch(reportFailure);
    });
    ui.check.addEventListener('click', () => {
      checkCode().catch(reportFailure);
    });
    // A new host means the running page is the wrong host, so the server stops and Run is offered again.
    ui.pageHost.addEventListener('change', () => {
      if (state.serverRunning) {
        window.runner.stopServer().catch(() => {});
        state.serverRunning = false;
        appendOutput('\nThe server stopped because the host changed.\n', 'status');
      }
      setRunning(false);
    });
    ui.stopRun.addEventListener('click', () => {
      window.runner.stopRun();
    });
  }

  // ---- Running a step's code ----

  function setRunning(running) {
    state.running = running;
    ui.stopRun.disabled = !(running || state.serverRunning);
    if (running) {
      ui.run.disabled = true;
      ui.check.disabled = true;
    } else if (state.code !== null) {
      if (state.code.server) updateServerButtons();
      else setRunEnabled(state.code.active !== null && !state.serverRunning);
    }
  }

  // A server step's buttons. Start server is off while the server runs. Test stays on, because it checks the running server.
  function updateServerButtons() {
    const hasLanguage = state.code !== null && state.code.active !== null;
    ui.run.disabled = !hasLanguage || state.serverRunning;
    ui.check.disabled = !hasLanguage;
  }

  // What Run and Check send. With the solutions open, that's the solution for the active language. Otherwise it's the
  // learner's text for the active language, edited or not. When another file is selected in a multi-file step, the text
  // kept for main is used, so Run always runs main in that case.
  function sourceForRun(code) {
    if (code.solutionsOpen) return code.solutions ? (code.solutions[code.active] ?? '') : '';
    if (code.file === 'prompt' || isReadOnlyView(code) || code.edit === 'none') return code.edits[code.active] ?? '';
    return ui.editor.value;
  }

  // Run for a page step: starts the chosen host and opens the page on it.
  async function startPageRun(code) {
    if (code.active === null || state.running || state.serverRunning || state.current === null) return;
    ui.output.textContent = '';
    state.activeOutput = null;
    setRunning(true);
    try {
      await window.runner.runPage(state.current.id, ui.pageHost.value, sourceForRun(code));
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
    } finally {
      if (!state.serverRunning) setRunning(false);
    }
  }

  async function runCode() {
    const code = state.code;
    if (state.page !== null && code !== null) {
      await startPageRun(code);
      return;
    }
    if (code !== null && code.server) {
      await startProjectServer(code);
      return;
    }
    if (code === null || code.active === null || state.running || state.current === null) return;
    const source = sourceForRun(code);
    ui.output.textContent = '';
    state.activeOutput = null;
    setRunning(true);
    try {
      await window.runner.runCode(state.current.id, code.active, source).catch(reportFailure);
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
      setRunning(false);
    }
  }

  // The Check button: a syntax check, then the output check if the syntax passes. Results are shown in the output pane.
  async function checkCode() {
    const code = state.code;
    if (code !== null && code.server) {
      await runProjectTests(code);
      return;
    }
    if (code === null || code.active === null || state.running || state.current === null) return;
    const language = code.active;
    const source = sourceForRun(code);
    ui.output.textContent = '';
    state.activeOutput = null;
    setRunning(true);
    try {
      reportCheck(language, await window.runner.checkCode(state.current.id, language, source));
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
    } finally {
      setRunning(false);
    }
  }

  // Offers the test report at the bottom of the output pane. The button opens it in the computer's text editor.
  function addReportButton() {
    const bar = document.createElement('div');
    bar.className = 'report-bar';
    const button = document.createElement('button');
    button.type = 'button';
    button.textContent = 'Open the test report in your text editor';
    button.addEventListener('click', async () => {
      try {
        await window.runner.openReport();
      } catch (error) {
        appendOutput(`${error.message}\n`, 'error');
      }
    });
    bar.append(button);
    ui.output.append(bar);
    ui.output.scrollTop = ui.output.scrollHeight;
  }

  // Offers each file a run created or changed, at the bottom of the output pane. Each button opens its file in the text editor.
  function addOutputButtons(files) {
    const bar = document.createElement('div');
    bar.className = 'report-bar';
    for (const name of files) {
      const button = document.createElement('button');
      button.type = 'button';
      button.textContent = `Open ${name} in your text editor`;
      button.addEventListener('click', async () => {
        try {
          await window.runner.openOutputFile(name);
        } catch (error) {
          appendOutput(`${error.message}\n`, 'error');
        }
      });
      bar.append(button);
    }
    ui.output.append(bar);
    ui.output.scrollTop = ui.output.scrollHeight;
  }

  // Lists each test in a test step, with its message and the expected and actual values where the framework gives them.
  function reportTests(result) {
    for (const test of result.tests) {
      if (test.skipped) {
        appendOutput(`skipped: ${test.name}\n`, 'status');
      } else if (test.passed) {
        appendOutput(`passed: ${test.name}\n`, 'status');
      } else {
        appendOutput(`failed: ${test.name}\n`, 'error');
        if (test.message) appendOutput(`  ${test.message}\n`, 'error');
        if (test.expected !== null) appendOutput(`  expected ${test.expected}, got ${test.actual}\n`, 'error');
      }
    }
    const { passed, failed, skipped } = result.summary;
    const counts = `${passed} passed, ${failed} failed${skipped ? `, ${skipped} skipped` : ''}.`;
    appendOutput(`\n${counts}\n`, failed === 0 ? 'status' : 'error');
    if (result.reportFile) addReportButton();
  }

  function reportCheck(language, result) {
    if (result.kind === 'tests') {
      reportTests(result);
    } else if (result.kind === 'diagnostics') {
      for (const item of result.items) {
        appendOutput(`main.${EXTENSIONS[language]}:${item.line}:${item.column} - error: ${item.message}\n`, 'error');
      }
      appendOutput(`\nCheck found ${result.items.length} problem${result.items.length === 1 ? '' : 's'}.\n`, 'status');
    } else if (result.kind === 'no-expected') {
      appendOutput('Check passed: no syntax errors. This step has no expected output to compare.\n', 'status');
    } else if (result.kind === 'passed') {
      appendOutput('Check passed: no errors, and the output matches the expected result.\n', 'status');
    } else {
      appendOutput('The output does not match the expected result.\n\nExpected:\n', 'error');
      appendOutput(`${result.expected}\n\nActual:\n`, 'error');
      appendOutput(`${result.actual}\n`, 'error');
    }
  }

  // ---- Server steps: the project's files, the server that keeps running, and its automatic check ----

  function renderServerFileSelect(code) {
    const files = code.active ? (code.projectFiles[code.active] ?? []) : [];
    const selected = code.file.startsWith('project:') ? code.file : `project:${files[0] ?? ''}`;
    ui.fileSelect.replaceChildren(
      ...files.map((name) => {
        const option = document.createElement('option');
        option.value = `project:${name}`;
        option.textContent = `${name} (read-only)`;
        option.selected = option.value === selected;
        return option;
      }),
    );
    ui.fileSelect.hidden = files.length < 2;
  }

  // Shows one file of the step's project, read only. The learner builds a project of their own, and this view is the
  // course's copy to compare it with.
  async function showServerCode(code) {
    const files = code.active ? (code.projectFiles[code.active] ?? []) : [];
    ui.solutions.hidden = true;
    ui.promptView.hidden = true;
    ui.modified.hidden = true;
    ui.resetSource.hidden = true;
    if (code.active === null || files.length === 0) {
      ui.editor.hidden = true;
      return;
    }
    if (!code.file.startsWith('project:') || !files.includes(code.file.slice('project:'.length))) {
      code.file = `project:${files[0]}`;
    }
    const name = code.file.slice('project:'.length);
    const key = `${code.active}:${name}`;
    try {
      if (!(key in code.projectText)) {
        code.projectText[key] = await window.runner.readProjectFile(code.id, code.active, name);
      }
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
      return;
    }
    // A newer selection may have been made while the file was read.
    if (state.code !== code || code.file !== `project:${name}`) return;
    ui.editor.hidden = false;
    ui.editor.readOnly = true;
    ui.editor.value = code.projectText[key];
    renderServerFileSelect(code);
    refreshHighlight().catch(reportFailure);
    if (!state.running) updateServerButtons();
  }

  // The request panel: a button opens the request editor, where the body can be changed, a new RequestId generated, and
  // the request sent to the running server. The last answer shows in the dialog, not beside the button.
  function renderRequestPanel(lesson) {
    const panel = ui.requestPanel;
    panel.replaceChildren();
    panel.hidden = !(lesson.server && lesson.server.request);
    if (panel.hidden) return;
    const request = lesson.server.request;
    const open = document.createElement('button');
    open.type = 'button';
    open.className = 'text-button primary';
    open.textContent = 'Send a request...';
    const dialog = buildRequestDialog(request);
    const editor = dialog.querySelector('textarea');
    const hasRequestId = Boolean(request.body) && Object.prototype.hasOwnProperty.call(request.body, 'RequestId');
    panel.append(open, dialog);
    open.addEventListener('click', () => {
      // Each time the dialog opens, it starts with a new RequestId. Generate replaces it with another one.
      if (hasRequestId && editor) putNewRequestId(editor);
      dialog.showModal();
    });
  }

  // Replaces the RequestId in the editor's JSON with a new GUID, keeping the other fields. Text that is not a JSON object is left alone,
  // so the caller sees the problem when the request is sent.
  function putNewRequestId(editor) {
    let body;
    try {
      body = JSON.parse(editor.value);
    } catch {
      return;
    }
    if (body === null || typeof body !== 'object' || Array.isArray(body)) return;
    body.RequestId = crypto.randomUUID();
    editor.value = JSON.stringify(body, null, 2) + '\n';
  }

  // The request editor: the body is editable text, Generate fills in a new RequestId, and Send posts the text as written.
  function buildRequestDialog(request) {
    const dialog = document.createElement('dialog');
    dialog.className = 'request-dialog';
    const title = document.createElement('h3');
    title.textContent = `${request.method} ${request.path}`;
    const hint = document.createElement('p');
    hint.className = 'request-hint';
    // A request with no body, such as a GET or a DELETE, has no editor: Send makes the request as it is.
    const hasBody = request.body !== undefined;
    hint.textContent = hasBody
      ? 'Send posts this text to the running server. The server starts first if it is not running.'
      : 'No request body required. Send makes this request to the running server, and the server starts first if it is not running.';
    // A lesson can name request headers. They are sent as written, and the editor does not change them.
    const sentHeaders = document.createElement('p');
    sentHeaders.className = 'request-hint';
    if (request.headers && Object.keys(request.headers).length > 0) {
      sentHeaders.textContent = `Sent with these headers: ${Object.entries(request.headers).map(([name, value]) => `${name}: ${value}`).join(', ')}`;
    }
    const editor = document.createElement('textarea');
    editor.spellcheck = false;
    editor.rows = 10;
    editor.value = hasBody ? JSON.stringify(request.body, null, 2) + '\n' : '';
    editor.hidden = !hasBody;
    const result = document.createElement('pre');
    result.className = 'request-answer';
    const showAnswer = (text) => {
      result.textContent = text;
    };
    const buttons = document.createElement('div');
    buttons.className = 'request-buttons';
    if (hasBody && Object.prototype.hasOwnProperty.call(request.body, 'RequestId')) {
      const generate = document.createElement('button');
      generate.type = 'button';
      generate.className = 'text-button';
      generate.textContent = 'Generate RequestId';
      generate.addEventListener('click', () => {
        let body;
        try {
          body = JSON.parse(editor.value);
        } catch {
          showAnswer('The request must be valid JSON before a RequestId can be generated.');
          return;
        }
        if (body === null || typeof body !== 'object' || Array.isArray(body)) {
          showAnswer('The request must be a JSON object.');
          return;
        }
        body.RequestId = crypto.randomUUID();
        editor.value = JSON.stringify(body, null, 2) + '\n';
      });
      buttons.append(generate);
    }
    const send = document.createElement('button');
    send.type = 'button';
    send.className = 'text-button primary';
    send.textContent = 'Send';
    const close = document.createElement('button');
    close.type = 'button';
    close.className = 'text-button';
    close.textContent = 'Close';
    buttons.append(send, close);
    const submit = async () => {
      if (state.running || state.code === null || state.code.active === null || state.current === null) return;
      send.disabled = true;
      showAnswer('Sending...');
      try {
        const sent = await window.runner.sendServerRequest(state.current.id, state.code.active, editor.value);
        const headerLines = Object.entries(sent.headers ?? {}).map(([name, value]) => `${name}: ${value}`);
        showAnswer([sent.status, ...headerLines, '', prettyBody(sent.body)].join('\n'));
      } catch (error) {
        showAnswer(error.message);
      } finally {
        send.disabled = false;
      }
    };
    send.addEventListener('click', submit);
    close.addEventListener('click', () => dialog.close());
    editor.addEventListener('keydown', (event) => {
      if (event.key === 'Enter' && event.ctrlKey) submit().catch(reportFailure);
    });
    dialog.append(title, hint, sentHeaders, editor, buttons, result);
    return dialog;
  }

  // Pretty-prints a JSON answer, and shows any other answer as it came.
  function prettyBody(text) {
    try {
      return JSON.stringify(JSON.parse(text), null, 2);
    } catch {
      return text;
    }
  }

  // Start server: the output pane shows the server's own output, and the step stays busy until the server is stopped.
  async function startProjectServer(code) {
    if (code.active === null || state.running || state.serverRunning || state.current === null) return;
    ui.output.textContent = '';
    state.activeOutput = null;
    setRunning(true);
    try {
      await window.runner.startServer(state.current.id, code.active);
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
    } finally {
      if (!state.serverRunning) setRunning(false);
    }
  }

  // Test: runs the step's automatic check against its server, starting the server first if it is not running.
  async function runProjectTests(code) {
    if (code.active === null || state.running || state.current === null) return;
    ui.output.textContent = '';
    state.activeOutput = null;
    state.testing = true;
    setRunning(true);
    try {
      await window.runner.runServerTests(state.current.id, code.active);
    } catch (error) {
      appendOutput(`${error.message}\n`, 'error');
      state.testing = false;
      setRunning(false);
    }
  }

  // A server event: it is ready to answer, or it has stopped.
  function handleServerEvent(event) {
    if (event.state === 'ready') {
      state.serverRunning = true;
      appendOutput(`\nThe server is ready at ${event.address}. Test runs the automatic check. Stop ends the server.\n`, 'status');
      if (!state.testing) setRunning(false);
    } else if (event.state === 'stopped') {
      state.serverRunning = false;
      const exit = event.code === null || event.code === undefined ? '' : ` with exit code ${event.code}`;
      appendOutput(`\nThe server stopped${exit}.\n`, 'status');
      if (!state.testing) setRunning(false);
    }
  }

  function handleRunEvent(event) {
    if (event.kind === 'stdout') {
      appendOutput(event.text);
    } else if (event.kind === 'stderr') {
      // Warnings are not failures, so they get the warning color. Other stderr stays red.
      appendOutput(event.text, /^\s*WARNING:/.test(event.text) ? 'warning' : 'error');
    } else if (event.kind === 'server') {
      handleServerEvent(event);
    } else if (event.kind === 'done') {
      state.testing = false;
      if (event.timedOut) {
        appendOutput('\nThe program was stopped because it ran for too long.\n', 'error');
      } else {
        appendOutput(`\nThe program finished with exit code ${event.code ?? 'unknown'}.\n`, 'status');
        if (event.reportFile) addReportButton();
      }
      if (event.outputFiles && event.outputFiles.length > 0) addOutputButtons(event.outputFiles);
      setRunning(false);
    }
  }

  // ---- Navigation: the lesson list, and showing a lesson ----

  // Draws the parts. A part is a heading that opens or closes its chapters, and only one part is open at a time. A
  // course without parts has one untitled group, which is drawn as a plain list.
  // Brings the selected row into view inside its pane. "nearest" moves the pane only when the row is out of sight.
  function scrollSelectedIntoView(pane) {
    const selected = pane.querySelector('.nav-row.selected');
    if (selected) selected.scrollIntoView({ block: 'nearest' });
  }

  function drawChapters() {
    ui.chapters.replaceChildren();
    for (const part of state.parts) {
      if (part.title === null) {
        for (const chapter of part.chapters) ui.chapters.append(chapterRow(chapter, false));
        continue;
      }
      const open = state.openPart === part.title;
      const heading = document.createElement('button');
      heading.type = 'button';
      heading.className = 'nav-row part' + (open ? ' open' : '');
      heading.textContent = (open ? '\u25BE ' : '\u25B8 ') + part.title;
      heading.addEventListener('click', () => {
        state.openPart = open ? null : part.title;
        drawChapters();
      });
      ui.chapters.append(heading);
      if (open) {
        for (const chapter of part.chapters) ui.chapters.append(chapterRow(chapter, true));
      }
    }
    scrollSelectedIntoView(ui.chapters);
  }

  function chapterRow(chapter, inPart) {
    const row = document.createElement('button');
    row.type = 'button';
    row.className = 'nav-row' + (inPart ? ' in-part' : '') + (chapter.id === state.chapterId ? ' selected' : '');
    row.textContent = chapter.label;
    row.addEventListener('click', () => openLesson(chapter.id));
    return row;
  }

  // Draws the parts and the steps of the current chapter. The part that holds the current chapter is opened.
  // The steps that have complete files and are open in the menu. A group opens by itself when the learner is on its step
  // or on its files, and otherwise stays closed until its triangle is pressed.
  const openFileGroups = new Set();
  // The step group that the learner last selected. Only a change of selection opens one group and closes the rest.
  let selectedGroup = null;

  // Draws the parts and the steps of the current chapter. The part that holds the current chapter is opened.
  function renderNavigation() {
    const owner = state.parts.find((part) => part.chapters.some((chapter) => chapter.id === state.chapterId));
    if (owner && owner.title !== null) state.openPart = owner.title;
    drawChapters();

    ui.lessons.replaceChildren();
    const chapter = state.catalog.find((candidate) => candidate.id === state.chapterId);
    if (!chapter) return;
    const current = state.current && state.current.id;
    const group = chapter.steps.find((step) => step.id === current || (step.files && step.files.id === current));
    const groupId = group ? group.id : null;
    if (groupId !== selectedGroup) {
      selectedGroup = groupId;
      openFileGroups.clear();
      if (group && group.files) openFileGroups.add(group.id);
    }
    for (const step of chapter.steps) {
      const expanded = Boolean(step.files) && openFileGroups.has(step.id);
      const row = document.createElement('button');
      row.type = 'button';
      row.className = 'nav-row step' + (step.id === current ? ' selected' : '');
      row.textContent = step.title;
      if (step.files) {
        // The triangle opens or closes the complete files. It doesn't open the step, so it stops the click there.
        const toggle = document.createElement('span');
        toggle.className = 'nav-toggle';
        toggle.textContent = expanded ? '\u25BE' : '\u25B8';
        toggle.title = expanded ? 'Hide the complete files' : 'Show the complete files';
        toggle.addEventListener('click', (event) => {
          event.stopPropagation();
          if (openFileGroups.has(step.id)) openFileGroups.delete(step.id);
          else openFileGroups.add(step.id);
          renderNavigation();
        });
        row.prepend(toggle);
      } else {
        // A step without complete files shows a dot in the same column as the triangles, so every title lines up.
        const dot = document.createElement('span');
        dot.className = 'nav-toggle nav-dot';
        dot.textContent = '\u2022';
        dot.setAttribute('aria-hidden', 'true');
        row.prepend(dot);
      }
      row.addEventListener('click', () => {
        if (step.files) openFileGroups.add(step.id);
        openLesson(step.id).catch(reportFailure);
      });
      ui.lessons.append(row);
      if (expanded) {
        const files = document.createElement('button');
        files.type = 'button';
        files.className = 'nav-row step sub' + (step.files.id === current ? ' selected' : '');
        files.textContent = step.files.title;
        files.addEventListener('click', () => openLesson(step.files.id));
        ui.lessons.append(files);
      }
    }
    scrollSelectedIntoView(ui.lessons);
  }

  function outputMessage(lesson) {
    if (lesson.kind === 'chapter') return 'This is a chapter introduction. There is no code to run.';
    if (lesson.kind === 'files') return 'These are complete files to copy into your project. There is no code to run here.';
    if (lesson.languages.length > 0) {
      return lesson.isTest ? 'Press Test to run the tests for this step in the language you chose.' : 'Press Run to run this step in the language you chose.';
    }
    return 'This step has no code to run.';
  }

  // Each open gets a number. A lesson that finishes loading after a later open has started is dropped, so a quick
  // second click (or a late sync from the other window) can't put an older lesson back on screen.
  let lessonRequest = 0;

  // fromMain is set when the pop-out shows a lesson because the main window synced it. The pop-out doesn't report
  // that move back, or the two windows would keep reopening each other's lesson.
  async function openLesson(id, options = {}) {
    const request = ++lessonRequest;
    let lesson;
    try {
      lesson = await window.runner.openLesson(id).catch(reportFailure);
    } catch (error) {
      showToast(error.message);
      return;
    }
    if (request !== lessonRequest) return;

    displayLesson(lesson);
    if (isPopout) {
      // The pop-out reports its own move, so the main window's lesson list and Next button follow it.
      if (!options.fromMain) window.runner.popoutNavigated(lesson.id);
      return;
    }
    try {
      await window.runner.visit(lesson.id);
    } catch (error) {
      showToast(`Progress could not be saved: ${error.message}`);
    }
    window.runner.syncPopout(lesson.id);
  }

  // Shows a lesson that has already been loaded. A normal move uses it, and so does a redraw after a progress reset.
  // The tab the learner is on stays put, so moving between steps doesn't switch them back to the Lesson tab.
  // KaTeX draws the math in the lesson, written as $...$ (inline) or $$...$$ (display). Code blocks are skipped.
  function renderMath(root) {
    if (!window.renderMathInElement) return;
    window.renderMathInElement(root, {
      delimiters: [
        { left: '$$', right: '$$', display: true },
        { left: '$', right: '$', display: false },
      ],
      ignoredTags: ['script', 'noscript', 'style', 'textarea', 'pre', 'code'],
      throwOnError: false,
    });
  }

  // Mermaid draws the diagrams in the lesson. The bundle is loaded in index.html before this script. Each diagram
  // keeps its source in data-source, so it can be drawn again when the theme changes.
  async function renderDiagrams() {
    const nodes = Array.from(ui.lesson.querySelectorAll('pre.mermaid'));
    if (nodes.length === 0 || !window.mermaid) return;
    nodes.forEach((node) => {
      node.removeAttribute('data-processed');
      node.textContent = node.dataset.source;
    });
    window.mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'strict',
      theme: document.body.classList.contains('light') ? 'default' : 'dark',
    });
    try {
      await window.mermaid.run({ nodes });
    } catch (error) {
      nodes.forEach((node) => {
        if (!node.querySelector('svg')) node.textContent = `Diagram error: ${error.message}`;
      });
    }
  }

  function displayLesson(lesson) {
    if (state.current) scrollPositions.set(state.current.id, ui.lesson.scrollTop);
    state.current = lesson;
    state.chapterId = lesson.id.split('/')[0];
    state.previous = lesson.previous;
    state.next = lesson.next;

    ui.title.textContent = lesson.title;
    // The HTML comes from the course's own Markdown, rendered with raw HTML turned off.
    ui.lesson.innerHTML = lesson.html;
    if (lesson.dataFiles && lesson.dataFiles.length > 0) ui.lesson.prepend(dataFileControl(lesson.dataFiles));
    indexLessonParts(ui.lesson);
    buildSamples(ui.lesson);
    decorateCodeBlocks(ui.lesson);
    renderMath(ui.lesson);
    renderDiagrams().catch(reportFailure);
    applyLanguage(currentLanguage());
    restoreProgress(lesson.progress || { quizzes: {}, spoilers: {} });
    ui.output.textContent = outputMessage(lesson);
    ui.next.disabled = lesson.next === null;
    ui.next.title = lesson.next ? `Next: ${lesson.next.title}` : 'This is the last lesson.';
    ui.nextHint.textContent = lesson.next ? lesson.next.title : '';
    ui.previous.disabled = lesson.previous === null;
    ui.previous.title = lesson.previous ? `Previous: ${lesson.previous.title}` : 'This is the first lesson.';
    ui.previousHint.textContent = lesson.previous ? lesson.previous.title : '';

    renderSource(lesson).catch(reportFailure);
    showTab(activeTab());
    ui.lesson.scrollTop = scrollPositions.get(lesson.id) || 0;
    renderNavigation();
  }

  // Redraws the lesson on screen from the saved progress, which has just been cleared.
  async function redrawCurrent() {
    if (!state.current) return;
    try {
      displayLesson(await window.runner.openLesson(state.current.id));
    } catch (error) {
      showToast(error.message);
    }
  }

  // ---- Sample data files: an Open button for each file a lesson works with ----

  // The Open File control: a label, the file name (a drop-down when a lesson has more than one file), an Open in text
  // editor checkbox that appears only for a plain-text file, and one Open button.
  function dataFileControl(files) {
    const wrap = document.createElement('span');
    wrap.className = 'data-control';

    const label = document.createElement('span');
    label.className = 'data-control-label';
    label.textContent = 'File';
    wrap.append(label);

    let selected = files[0];
    if (files.length === 1) {
      const name = document.createElement('span');
      name.className = 'data-control-name';
      name.textContent = files[0].name;
      wrap.append(name);
    } else {
      const select = document.createElement('select');
      select.className = 'file-select';
      select.setAttribute('aria-label', 'File');
      for (const file of files) {
        const option = document.createElement('option');
        option.value = file.name;
        option.textContent = file.name;
        select.append(option);
      }
      select.addEventListener('change', () => {
        selected = files.find((file) => file.name === select.value);
        syncEditorChoice();
      });
      wrap.append(select);
    }

    const editorChoice = document.createElement('label');
    editorChoice.className = 'data-control-editor';
    const checkbox = document.createElement('input');
    checkbox.type = 'checkbox';
    editorChoice.append(checkbox, document.createTextNode(' open as text'));
    wrap.append(editorChoice);

    // The checkbox is offered only for a file that can be read as plain text. It is ticked for a text file, by default.
    function syncEditorChoice() {
      editorChoice.hidden = !selected.text;
      checkbox.checked = selected.text;
    }
    syncEditorChoice();

    const open = document.createElement('button');
    open.type = 'button';
    open.className = 'data-file-button';
    open.textContent = 'Open';
    open.addEventListener('click', () => {
      if (selected.text && checkbox.checked) {
        openDataFileInEditor(selected.name).catch(reportFailure);
      } else {
        openDataFile(selected.name).catch(reportFailure);
      }
    });
    wrap.append(open);
    return wrap;
  }

  async function openDataFile(name) {
    try {
      await window.runner.openDataFile(name).catch(reportFailure);
    } catch (error) {
      showToast(error.message);
    }
  }

  async function openDataFileInEditor(name) {
    try {
      await window.runner.openDataFileInEditor(name).catch(reportFailure);
    } catch (error) {
      showToast(error.message);
    }
  }

  // ---- Quizzes and spoilers ----

  // A quiz answer: the chosen answer shows its explanation beneath it, and a wrong answer is marked in red.
  // The listener is added once, to the lesson pane, so it keeps working for every lesson shown in it.
  function wireQuizzes(root) {
    root.addEventListener('change', (event) => {
      const input = event.target;
      if (!(input instanceof HTMLInputElement) || input.type !== 'radio') return;
      const quiz = input.closest('[data-quiz]');
      if (!quiz) return;

      const choices = Array.from(quiz.querySelectorAll('.quiz-choice'));
      for (const choice of choices) {
        choice.classList.remove('right', 'picked-wrong');
        choice.querySelector('.quiz-explain').hidden = true;
        if (choice.dataset.correct === 'true') choice.classList.add('right');
      }
      const picked = choices.find((choice) => choice.querySelector('input').checked);
      if (!picked) return;
      if (picked.dataset.correct !== 'true') picked.classList.add('picked-wrong');
      picked.querySelector('.quiz-explain').hidden = false;
      if (!restoring) saveProgress('quiz', Number(quiz.dataset.quizIndex), choices.indexOf(picked));
    });
  }

  // Every code block in a lesson gets a copy glyph. It shows on hover, and it copies the block's text, not the button.
  // The glyph is added once per container, so redrawing a lesson doesn't stack buttons. A sample's highlighted view is
  // skipped here, because its container gets the glyph instead.
  function decorateCodeBlocks(root) {
    for (const pre of root.querySelectorAll('pre:not(.sample-highlight)')) {
      addCopyGlyph(pre, () => (pre.querySelector('code') || pre).textContent);
    }
  }

  function addCopyGlyph(container, textOf) {
    if (container.dataset.copyReady === 'true') return;
    container.dataset.copyReady = 'true';
    container.style.position = 'relative';

    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'code-copy';
    button.title = 'Copy code';
    button.setAttribute('aria-label', 'Copy code');
    button.innerHTML = window.icon('copy');
    Object.assign(button.style, {
      position: 'absolute',
      top: '6px',
      right: '6px',
      zIndex: '2',
      opacity: '0',
      transition: 'opacity 0.15s',
      border: 'none',
      background: 'transparent',
      color: 'inherit',
      cursor: 'pointer',
      padding: '2px',
      lineHeight: '0',
    });
    button.addEventListener('click', (event) => {
      event.stopPropagation();
      copyText(textOf(), button);
    });
    container.append(button);
    container.addEventListener('mouseenter', () => {
      button.style.opacity = '1';
    });
    container.addEventListener('mouseleave', () => {
      button.style.opacity = '0';
    });
  }

  // The text style shared by a sample's highlighted view and its editor, so the two line up exactly.
  function sampleTextStyle(extra) {
    return Object.assign(
      {
        fontFamily: 'Consolas, "Cascadia Mono", monospace',
        // Relative to the lesson text, so Ctrl+wheel zoom changes the samples along with the rest of the lesson.
        fontSize: '0.93em',
        lineHeight: '1.5',
        padding: '10px 12px',
        margin: '0',
        border: 'none',
        whiteSpace: 'pre',
        tabSize: '4',
        boxSizing: 'border-box',
        wordBreak: 'normal',
      },
      extra,
    );
  }

  // Turns each sample in a lesson's examples into an editor. The highlighted code sits under a transparent text area,
  // so the learner types into a normal editor and sees colored code. Each sample has its own Run, Reset, and output.
  function buildSamples(root) {
    for (const sample of root.querySelectorAll('[data-sample]')) {
      if (sample.dataset.built === 'true') continue;
      sample.dataset.built = 'true';
      const language = sample.dataset.language;
      const pre = sample.querySelector('pre');
      const code = pre.querySelector('code') || pre;
      const source = code.textContent;
      pre.classList.add('sample-highlight');

      const frame = document.createElement('div');
      frame.className = 'sample-code';
      frame.style.position = 'relative';
      frame.style.margin = '0 0 8px';

      const editor = document.createElement('textarea');
      editor.className = 'sample-editor';
      editor.spellcheck = false;
      editor.wrap = 'off';
      editor.value = source;
      editor.rows = Math.max(1, source.split('\n').length);
      Object.assign(
        editor.style,
        sampleTextStyle({
          display: 'block',
          width: '100%',
          position: 'relative',
          resize: 'none',
          overflow: 'hidden',
          background: 'transparent',
          color: 'transparent',
          caretColor: 'CanvasText',
          outline: 'none',
        }),
      );
      // The highlighted view is placed over the editor. It doesn't take the pointer, so clicks reach the text area.
      Object.assign(
        pre.style,
        sampleTextStyle({
          position: 'absolute',
          top: '0',
          left: '0',
          right: '0',
          bottom: '0',
          overflow: 'hidden',
          pointerEvents: 'none',
        }),
      );
      code.style.fontFamily = 'inherit';

      const refresh = async () => {
        try {
          code.innerHTML = (await window.runner.highlight(editor.value, language)) + '\n';
          pre.scrollTop = editor.scrollTop;
          pre.scrollLeft = editor.scrollLeft;
        } catch {
          code.textContent = editor.value + '\n';
        }
      };

      const actions = document.createElement('div');
      Object.assign(actions.style, { display: 'flex', gap: '8px', marginBottom: '6px' });
      const run = document.createElement('button');
      run.type = 'button';
      run.textContent = 'Run';
      const reset = document.createElement('button');
      reset.type = 'button';
      reset.textContent = 'Reset';
      for (const button of [run, reset]) {
        Object.assign(button.style, { padding: '3px 12px', cursor: 'pointer' });
      }
      actions.append(run, reset);

      const output = document.createElement('pre');
      output.className = 'sample-output';
      output.hidden = true;
      Object.assign(output.style, sampleTextStyle({ maxHeight: '260px', overflow: 'auto', marginTop: '8px' }));

      editor.addEventListener('input', refresh);
      editor.addEventListener('scroll', () => {
        pre.scrollTop = editor.scrollTop;
        pre.scrollLeft = editor.scrollLeft;
      });
      reset.addEventListener('click', () => {
        editor.value = source;
        refresh().catch(reportFailure);
      });
      run.addEventListener('click', async () => {
        if (state.running || state.current === null) return;
        output.textContent = '';
        output.hidden = false;
        state.activeOutput = output;
        setRunning(true);
        try {
          await window.runner.runSample(state.current.id, language, editor.value);
        } catch (error) {
          appendOutput(`${error.message}\n`, 'error');
          setRunning(false);
        }
      });

      frame.append(pre, editor);
      sample.replaceChildren(frame, actions, output);
      addCopyGlyph(frame, () => editor.value);
      refresh().catch(reportFailure);
    }
  }

  // Each quiz and spoiler in a lesson is numbered from the top, so its saved state can be matched on the next run.
  function indexLessonParts(root) {
    root.querySelectorAll('[data-quiz]').forEach((quiz, index) => {
      quiz.dataset.quizIndex = String(index);
    });
    root.querySelectorAll('[data-spoiler]').forEach((spoiler, index) => {
      spoiler.dataset.spoilerIndex = String(index);
    });
  }

  // Puts back the quiz answers and spoiler states saved for this lesson. Restoring doesn't save again.
  function restoreProgress(progress) {
    restoring = true;
    try {
      for (const quiz of ui.lesson.querySelectorAll('[data-quiz]')) {
        const chosen = progress.quizzes[quiz.dataset.quizIndex];
        if (chosen === undefined) continue;
        const radio = quiz.querySelectorAll('input[type="radio"]')[chosen];
        if (radio) {
          radio.checked = true;
          radio.dispatchEvent(new Event('change', { bubbles: true }));
        }
      }
      for (const spoiler of ui.lesson.querySelectorAll('[data-spoiler]')) {
        if (progress.spoilers[spoiler.dataset.spoilerIndex] === true) {
          setSpoilerOpen(spoiler, true);
        }
      }
    } finally {
      restoring = false;
    }
  }

  // Saves one answer or spoiler state for the lesson on screen. A failed save is shown as a message.
  function saveProgress(kind, index, value) {
    if (!state.current) return;
    window.runner.recordProgress(state.current.id, kind, index, value).catch((error) => {
      showToast(`Progress could not be saved: ${error.message}`);
    });
  }

  function setSpoilerOpen(spoiler, open) {
    const toggle = spoiler.querySelector('.spoiler-toggle');
    spoiler.querySelector('.spoiler-body').hidden = !open;
    toggle.setAttribute('aria-expanded', String(open));
    toggle.textContent = open ? 'Hide example (spoiler)' : 'Show example (spoiler)';
  }

  // Clicks inside the lesson: spoilers, language tabs in examples, and links.
  ui.lesson.addEventListener('click', (event) => {
    const target = event.target instanceof Element ? event.target : null;
    const toggle = target ? target.closest('.spoiler-toggle') : null;
    if (toggle) {
      const spoiler = toggle.closest('[data-spoiler]');
      const opening = spoiler.querySelector('.spoiler-body').hidden;
      setSpoilerOpen(spoiler, opening);
      if (!restoring) saveProgress('spoiler', Number(spoiler.dataset.spoilerIndex), opening);
      return;
    }

    // A language tab shows that language's example in every examples block, and the choice is remembered.
    const language = target ? target.closest('.language-tab') : null;
    if (language) {
      chooseLanguage(language.dataset.language);
      applyLanguage(language.dataset.language);
      return;
    }

    // Links open in the learner's browser, not in the runner.
    const link = target ? target.closest('a[href]') : null;
    if (link) {
      event.preventDefault();
      window.runner.openExternal(link.getAttribute('href'));
    }
  });

  // ---- Next, Previous, the keyboard, and the buttons ----

  ui.next.addEventListener('click', () => {
    if (state.next) openLesson(state.next.id).catch(reportFailure);
  });

  ui.previous.addEventListener('click', () => {
    if (state.previous) openLesson(state.previous.id).catch(reportFailure);
  });

  // Ctrl+Left and Ctrl+Right move the cursor by word inside the editor, so they only change lesson elsewhere.
  document.addEventListener('keydown', (event) => {
    if (event.key === 'F5') {
      // F5 runs the step, and Ctrl+F5 checks it. Both do what the buttons do, and the browser's reload is turned off.
      event.preventDefault();
      if (event.ctrlKey) checkCode().catch(reportFailure);
      else runCode().catch(reportFailure);
      return;
    }
    if (event.key === 'Escape' && state.running) {
      window.runner.stopRun();
      return;
    }
    if (!event.ctrlKey || event.altKey || event.shiftKey) return;
    if (event.target === ui.editor) return;
    if (event.key === 'ArrowRight' && state.next) {
      event.preventDefault();
      openLesson(state.next.id).catch(reportFailure);
    } else if (event.key === 'ArrowLeft' && state.previous) {
      event.preventDefault();
      openLesson(state.previous.id).catch(reportFailure);
    }
  });

  function setupButtons() {
    wireQuizzes(ui.lesson);
    // Ctrl+Alt+Shift+Backspace clears saved progress: quiz answers, spoiler states, the last lesson, visited steps,
    // and solution reveals.
    document.addEventListener('keydown', (event) => {
      if (event.ctrlKey && event.altKey && event.shiftKey && event.key === 'Backspace') {
        event.preventDefault();
        window.runner.resetProgress();
      }
    });
    if (window.runner) {
      window.runner.onProgressReset(() => {
        redrawCurrent().catch(reportFailure);
        showToast('Progress reset');
      });
      window.runner.onRunEvent((event) => handleRunEvent(event));
    }
    document.getElementById('copy-output').addEventListener('click', (event) => {
      copyText(ui.output.textContent, event.currentTarget);
    });
    document.getElementById('clear').addEventListener('click', () => {
      ui.output.textContent = '';
    });
    document.getElementById('copy-source').addEventListener('click', (event) => {
      if (activeTab() === 'lesson') {
        copyText(state.current ? state.current.markdown : '', event.currentTarget);
      } else {
        copyText(ui.promptView.hidden ? (ui.editor.hidden ? ui.solutionCode.textContent : ui.editor.value) : ui.promptView.textContent, event.currentTarget);
      }
    });
    document.getElementById('popout').addEventListener('click', () => {
      if (state.current) window.runner.popOutLesson(state.current.id);
      // The main pane moves to Source, so the code stays in view while the lesson is in its own window.
      showTab('source');
    });
    document.getElementById('popout-copy').addEventListener('click', (event) => {
      copyText(state.current ? state.current.markdown : '', event.currentTarget);
    });
    document.getElementById('popout-dock').addEventListener('click', () => {
      window.runner.closePopout();
    });
    document.getElementById('redock-button').addEventListener('click', () => {
      window.runner.closePopout();
    });
  }

  function setupPopoutState() {
    if (!window.runner) return;
    window.runner.onPopoutState((popoutState) => {
      state.popoutOpen = popoutState.open;
      refreshPaneVisibility();
    });
    // The pop-out moved to another lesson. Follow it, unless the main window already shows that lesson.
    window.runner.onPageNavigated((id) => {
      if (!state.current || state.current.id !== id) openLesson(id).catch(reportFailure);
    });
  }

  // ---- Startup ----

  // Drag handles between the panes. Sizes are kept in localStorage, and a failure to read or save them is ignored.
  function setupSplitters() {
    const sidebar = document.querySelector('.sidebar');
    const sourcePane = document.querySelector('.source-pane');
    const app = document.querySelector('.app');
    let layout = {};
    try { layout = JSON.parse(localStorage.getItem('runnerLayout') || '{}') || {}; } catch (_error) { layout = {}; }
    const clamp = (value, low, high) => Math.min(Math.max(value, low), Math.max(low, high));
    if (layout.sidebar) sidebar.style.width = `${layout.sidebar}px`;
    if (layout.source) sourcePane.style.height = `${layout.source}px`;
    const chapters = document.getElementById('chapters');
    if (layout.chapters) chapters.style.height = `${layout.chapters}px`;

    const drag = (handle, onMove) => {
      handle.addEventListener('pointerdown', (event) => {
        event.preventDefault();
        handle.setPointerCapture(event.pointerId);
        handle.classList.add('dragging');
        const move = (moveEvent) => onMove(moveEvent);
        const up = () => {
          handle.removeEventListener('pointermove', move);
          handle.removeEventListener('pointerup', up);
          handle.classList.remove('dragging');
          try { localStorage.setItem('runnerLayout', JSON.stringify(layout)); } catch (_error) { /* not saved, not critical */ }
        };
        handle.addEventListener('pointermove', move);
        handle.addEventListener('pointerup', up);
      });
    };

    const vertical = document.getElementById('split-sidebar');
    drag(vertical, (() => {
      let startX = 0;
      let startWidth = 0;
      let started = false;
      return (event) => {
        if (!started) { startX = event.clientX; startWidth = sidebar.getBoundingClientRect().width; started = true; }
        layout.sidebar = Math.round(clamp(startWidth + event.clientX - startX, 220, window.innerWidth * 0.6));
        sidebar.style.width = `${layout.sidebar}px`;
      };
    })());

    const horizontal = document.getElementById('split-output');
    drag(horizontal, (() => {
      let startY = 0;
      let startHeight = 0;
      let started = false;
      return (event) => {
        if (!started) { startY = event.clientY; startHeight = sourcePane.getBoundingClientRect().height; started = true; }
        layout.source = Math.round(clamp(startHeight - (event.clientY - startY), 200, app.getBoundingClientRect().height - 140));
        sourcePane.style.height = `${layout.source}px`;
      };
    })());

    const chapterSplit = document.getElementById('split-chapters');
    drag(chapterSplit, (() => {
      let startY = 0;
      let startHeight = 0;
      let started = false;
      return (event) => {
        if (!started) { startY = event.clientY; startHeight = chapters.getBoundingClientRect().height; started = true; }
        layout.chapters = Math.round(clamp(startHeight + event.clientY - startY, 120, sidebar.getBoundingClientRect().height - 160));
        chapters.style.height = `${layout.chapters}px`;
      };
    })());
  }

  // Async calls from event handlers end here, so a failure is logged instead of going unhandled.
  function reportFailure(error) {
    console.error(error);
  }

  async function start() {
    setupGlyphs();
    setupTheme();
    setupZoom();
    setupSplitters();
    setupTabs();
    setupSource();
    setupButtons();
    // The runner starts on the Lesson tab. After that, moving between steps keeps whichever tab the learner is on.
    showTab('lesson');

    if (!window.runner) {
      ui.title.textContent = 'The runner could not connect to its main process.';
      return;
    }

    if (isPopout) {
      document.body.classList.add('popout');
      // The pop-out shows the lesson given in the address, and follows the main window when it's asked to.
      window.runner.onShowLesson((id) => {
        // The main window's sync arrives for the lesson already shown after a pop-out move. Ignore it, so the two
        // windows don't loop. A sync for another lesson is shown without being reported back.
        if (!state.current || state.current.id !== id) openLesson(id, { fromMain: true }).catch(reportFailure);
      });
      await openLesson(startLesson || (await firstLessonId()));
      return;
    }

    setupPopoutState();
    state.popoutOpen = (await window.runner.popoutState()).open;
    refreshPaneVisibility();

    try {
      state.catalog = await window.runner.listCatalog();
      state.parts = await window.runner.listParts();
      if (state.catalog.length === 0) {
        ui.title.textContent = 'No chapters were found.';
        return;
      }
      const known = new Set(
        state.catalog.flatMap((chapter) => [
          chapter.id,
          ...chapter.steps.flatMap((step) => [step.id, ...(step.files ? [step.files.id] : [])]),
        ]),
      );
      const saved = await window.runner.getState();
      const startId = saved.lastStep && known.has(saved.lastStep) ? saved.lastStep : state.catalog[0].id;
      await openLesson(startId).catch(reportFailure);
    } catch (error) {
      ui.title.textContent = 'The course could not be loaded.';
      showToast(error.message);
    }
  }

  async function firstLessonId() {
    const catalog = await window.runner.listCatalog();
    return catalog.length ? catalog[0].id : '';
  }

  // The pop-out has no chapter list, so its Next button needs the catalog too.
  if (isPopout && window.runner) {
    Promise.all([window.runner.listCatalog(), window.runner.listParts()]).then(([catalog, parts]) => {
      state.catalog = catalog;
      state.parts = parts;
    });
  }

  start().catch(reportFailure);
})();
