// core-independent check: every read-only examples block in a lesson matches the sample file it shows.
// C# and Python must match exactly. JavaScript must match after the library import is changed to the examples layout.
// Run from the course root: node scripts/check-examples.mjs
import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve(path.dirname(new URL(import.meta.url).pathname), '..');
const problems = [];
let checked = 0;

for (const chapter of fs.readdirSync(root).filter((name) => /^ch\d\d-/.test(name))) {
  for (const step of fs.readdirSync(path.join(root, chapter))) {
    const lessonFile = path.join(root, chapter, step, 'lesson.md');
    if (!fs.existsSync(lessonFile)) continue;
    const block = fs.readFileSync(lessonFile, 'utf8').match(/~~~examples readonly\n([\s\S]*?)\n~~~/);
    if (!block) continue;
    const expected = {
      csharp: path.join(root, 'samples', 'csharp', 'examples', chapter, step, 'Program.cs'),
      python: path.join(root, 'samples', 'python', 'examples', chapter, `${step}.py`),
      javascript: path.join(root, 'samples', 'javascript', 'examples', chapter, `${step}.js`),
    };
    for (const fence of block[1].matchAll(/```(\w+)\n([\s\S]*?)\n```/g)) {
      const file = expected[fence[1]];
      if (!file) continue;
      let code = fence[2];
      if (fence[1] === 'javascript') code = code.replaceAll("'./loancalculator/", "'../../loancalculator/");
      checked += 1;
      if (!fs.existsSync(file)) problems.push(`${path.relative(root, file)} is missing`);
      else if (fs.readFileSync(file, 'utf8') !== code + '\n') problems.push(`${path.relative(root, file)} does not match ${chapter}/${step}/lesson.md`);
    }
  }
}

if (problems.length > 0) {
  console.log(problems.join('\n'));
  process.exitCode = 1;
} else {
  console.log(`All ${checked} read-only example blocks match their sample files.`);
}
