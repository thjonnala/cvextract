import { readFileSync, writeFileSync } from 'node:fs';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const md = readFileSync(join(here, '..', '..', 'DESIGN.md'), 'utf8');

// Slugs in heading order so output files sort/name nicely.
const names = [
  '01-system-context',
  '02-container',
  '03-component-backend',
  '04-class',
  '05-sequence-analyze',
  '06-sequence-load-roles',
  '07-flow-analyze-pipeline',
  '08-state-frontend',
  '09-er-data-model',
  '10-dfd-level1',
  '11-deployment',
  '13-config-toggles',
  '14-cicd-architecture',
];

const blocks = [...md.matchAll(/```mermaid\r?\n([\s\S]*?)```/g)].map((m) => m[1].trim());
console.log(`Found ${blocks.length} mermaid blocks`);

blocks.forEach((code, i) => {
  const name = names[i] ?? `diagram-${String(i + 1).padStart(2, '0')}`;
  writeFileSync(join(here, `${name}.mmd`), code + '\n', 'utf8');
  console.log(`wrote ${name}.mmd`);
});
