// Prepares the LAB-004 corpus: short paragraphs from one Wikipedia snapshot (English and Portuguese), selected
// deterministically. Maintainer tooling only; the application never runs it. See README.md in this folder.
import { createHash } from 'node:crypto';
import { access, readFile, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const source = 'wikimedia/wikipedia';
const snapshot = '20231101';
const thresholds = { minWords: 70, maxWords: 200, maxCharacters: 1400 };
const here = dirname(fileURLToPath(import.meta.url));
// The corpus always has 10,000 passages (5,000 per language) and is written next to this script, as corpus.jsonl and
// manifest.json. The lab loads its first 100 or all 10,000.
const count = 10000;
const files = { corpus: join(here, 'corpus.jsonl'), manifest: join(here, 'manifest.json') };
const sha = (text) => createHash('sha256').update(text).digest('hex');

// The source removes templates (pronunciations, converted units, some names), which leaves gaps such as
// "República da , é", "covers an area of , making" or empty parentheses. A paragraph with any of these
// patterns is rejected and the next paragraph of the article is tried. Records are never edited by hand,
// so the first N records stay identical for every corpus size.
const qualityFilters = [
  ['empty-or-punctuation-parenthesis', (text) => /\(\s*[,;:.)]/u.test(text)],
  ['punctuation-before-closing-parenthesis', (text) => /[,;:]\s*\)/u.test(text)],
  ['space-before-punctuation', (text) => /\s[,;:.!?](?=\s|$)/u.test(text)],
  ['starts-with-parenthesis', (text) => /^\(/u.test(text)],
  ['article-before-parenthesis', (text) => /^(?:O|A|Os|As|The|An?)\s\(/u.test(text)],
  ['dangling-operator', (text) => /:\s\+\s/u.test(text)],
  ['unbalanced-parentheses', (text) => (text.match(/\(/gu) ?? []).length !== (text.match(/\)/gu) ?? []).length],
  // Wikitext the parser left in place, such as {{quote|...}} or <ref>...</ref>.
  ['wiki-markup', (text) => /[{}<>|]|\[\[|\]\]/u.test(text)],
];

export const qualityIssues = (text) => qualityFilters.filter(([, test]) => test(text)).map(([name]) => name);

const { values: args } = parseArgs({
  options: {
    revision: { type: 'string' },
    'self-test': { type: 'boolean' },
  },
});

/** The first paragraph of the article that fits the thresholds, passes the filters and was not seen before. */
function candidate(row, language, seen) {
  for (const paragraph of row.text.split(/\n+/u)) {
    const text = paragraph.trim().replace(/\s+/gu, ' ');
    const words = text.split(' ').length;
    if (words < thresholds.minWords || words > thresholds.maxWords || [...text].length > thresholds.maxCharacters) continue;
    if (qualityIssues(text).length > 0) continue;
    const digest = sha(text);
    if (seen.has(digest)) continue;
    seen.add(digest);
    return {
      id: `${language}:${row.id}:${digest.slice(0, 16)}`,
      language,
      title: row.title,
      source_url: row.url,
      article_id: String(row.id),
      text,
      text_sha256: digest,
    };
  }
}

/** Retries transient failures (rate limits, server errors, dropped connections) with exponential back-off. */
async function withRetry(action, description) {
  for (let attempt = 0; ; attempt++) {
    try {
      return await action();
    } catch (error) {
      if (attempt === 3 || error?.permanent) throw error;
      console.warn(`Retrying ${description} after: ${error.message}`);
      await new Promise((resolve) => setTimeout(resolve, 2000 * 2 ** attempt));
    }
  }
}

async function getJson(url) {
  return withRetry(async () => {
    const response = await fetch(url, { signal: AbortSignal.timeout(60000) });
    if (!response.ok) {
      const error = new Error(`HTTP ${response.status}: ${url}`);
      error.permanent = ![429, 500, 502, 503, 504].includes(response.status);
      throw error;
    }
    // The Hugging Face API pages long lists with a Link header (rel="next").
    const next = response.headers.get('link')?.match(/<([^>]+)>;\s*rel="next"/u)?.[1];
    return { body: await response.json(), next };
  }, url);
}

async function listParquetFiles(language, revision) {
  const files = [];
  let url = `https://huggingface.co/api/datasets/${source}/tree/${revision}/${snapshot}.${language}`;
  while (url) {
    const { body, next } = await getJson(url);
    files.push(...body.filter((entry) => entry.type === 'file' && entry.path.endsWith('.parquet')));
    url = next;
  }
  if (files.length === 0) throw Error(`No parquet files for ${language}`);
  return files.sort((a, b) => a.path.localeCompare(b.path, 'en'));
}

async function* stream(language, revision, seen, parquet, compressors) {
  for (const entry of await listParquetFiles(language, revision)) {
    const url = `https://huggingface.co/datasets/${source}/resolve/${revision}/${entry.path}`;
    const file = await withRetry(() => parquet.asyncBufferFromUrl({ url }), url);
    const metadata = await withRetry(() => parquet.parquetMetadataAsync(file), `metadata of ${url}`);
    const total = Number(metadata.num_rows);
    if (!Number.isSafeInteger(total) || total < 1) throw Error('Invalid parquet row count');
    for (let start = 0; start < total; start += 128) {
      const end = Math.min(start + 128, total);
      const rows = await withRetry(
        () => parquet.parquetReadObjects({ file, metadata, compressors, columns: ['id', 'url', 'title', 'text'], rowStart: start, rowEnd: end }),
        `rows ${start}-${end} of ${url}`,
      );
      for (const row of rows) {
        const record = candidate(row, language, seen);
        if (record) yield record;
      }
    }
  }
}

async function installedVersion(name) {
  const manifest = JSON.parse(await readFile(join(here, 'node_modules', name, 'package.json'), 'utf8'));
  return manifest.version;
}

function selfTest() {
  const seen = new Set();
  const row = { id: '1', title: 'Fixture', url: 'https://example.org', text: Array(80).fill('word').join(' ') };
  const first = candidate(row, 'en', seen);
  if (!first || candidate(row, 'pt', seen) || first.text_sha256 !== sha(row.text)) throw Error('Self-test failed: selection');
  const damaged = {
    'empty-or-punctuation-parenthesis': 'Alaska ( ) is a state',
    'punctuation-before-closing-parenthesis': 'Alemanha (, ) é um país',
    'space-before-punctuation': 'covers an area of , making it',
    'starts-with-parenthesis': '(, ou , Hayq), denominada',
    'article-before-parenthesis': 'O (Ananas comosus) é',
    'dangling-operator': 'Antropologia (do grego: + é)',
    'unbalanced-parentheses': 'Antropologia (do grego é',
    'wiki-markup': '{{quote|Os homens de Cabul}}<ref>x</ref>',
  };
  for (const [name, text] of Object.entries(damaged)) {
    if (!qualityIssues(text).includes(name)) throw Error(`Self-test failed: ${name}`);
  }
  if (qualityIssues('A sentence (with a normal note), and 3.5 km.').length > 0) throw Error('Self-test failed: clean text');
  console.log('Local selection, deduplication and quality filter self-test passed');
}

async function main() {
  if (args['self-test']) return selfTest();

  if (!/^[a-f0-9]{40}$/u.test(args.revision ?? '')) throw Error('Provide --revision FULL_SHA');
  // Never overwrite a corpus: a database loaded from it would no longer match it.
  for (const file of Object.values(files)) {
    try {
      await access(file);
      throw Error(`${file} already exists; remove it first to generate the corpus again`);
    } catch (error) {
      if (error.code !== 'ENOENT') throw error;
    }
  }

  const parquet = await import('hyparquet');
  const { compressors } = await import('hyparquet-compressors');
  const seen = new Set();
  const records = [];
  const streams = ['en', 'pt'].map((language) => stream(language, args.revision, seen, parquet, compressors));
  for (let i = 0; i < count / 2; i++) {
    for (const s of streams) {
      const next = await s.next();
      if (next.done) throw Error('Not enough qualifying paragraphs');
      records.push(next.value);
    }
    if (records.length % 100 === 0) console.log(`Selected ${records.length}/${count}`);
  }

  const payload = records.map((record) => JSON.stringify(record)).join('\n') + '\n';
  const manifest = {
    status: 'candidate-unreviewed',
    source,
    snapshot,
    revision: args.revision,
    count,
    languages: { en: count / 2, pt: count / 2 },
    sha256: sha(payload),
    node: process.version,
    script_sha256: sha(await readFile(fileURLToPath(import.meta.url))),
    packages: {
      hyparquet: await installedVersion('hyparquet'),
      'hyparquet-compressors': await installedVersion('hyparquet-compressors'),
    },
    selection:
      'Sorted parquet paths, original row order, first qualifying paragraph per article, normalized whitespace, exact text deduplication, alternating languages; no random sampling.',
    thresholds,
    quality_filters: qualityFilters.map(([name]) => name),
    known_bias:
      'The first articles of the snapshot in their original order: mostly titles starting with "A", many countries and regions, and some topics present in both languages. Not a statistical sample of Wikipedia.',
    modifications: 'Each record is one paragraph of the article with whitespace normalized.',
    license_source_card: 'Hugging Face card metadata: cc-by-sa-3.0, gfdl',
    license_terms_of_use: 'Wikimedia Terms of Use, section 7: CC BY-SA 4.0 and GFDL for text',
    license_review: 'pending',
    redistribution: 'not approved; keep local',
    model_input_review: 'pending',
  };

  await writeFile(files.corpus, payload, { flag: 'wx' });
  await writeFile(files.manifest, JSON.stringify(manifest, null, 2) + '\n', { flag: 'wx' });
  console.log(`Candidate: ${count} records; SHA-256 ${manifest.sha256}. Review before redistribution.`);
}

main().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
