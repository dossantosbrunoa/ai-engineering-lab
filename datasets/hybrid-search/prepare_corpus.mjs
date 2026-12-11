// LAB-005 corpus preparation: Wikipedia articles pinned by revision ID (see article_selection.json and README.md).
// Reads the HTML of each pinned revision (MediaWiki REST API, kept in raw/ as a local cache), takes the body
// paragraphs, keeps the first qualifying ones and writes corpus.jsonl and manifest.json. No text is edited by hand.
import { createHash } from 'node:crypto';
import { access, mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';
import { parse } from 'parse5';
import { cutoff, get, revisionUrl, source, wikiHost } from './wikipedia.mjs';

const thresholds = { minWords: 70, maxWords: 200, maxCharacters: 1400 };
const here = dirname(fileURLToPath(import.meta.url));
const files = { corpus: join(here, 'corpus.jsonl'), manifest: join(here, 'manifest.json'), cache: join(here, 'raw') };
const sha = (text) => createHash('sha256').update(text).digest('hex');

// Rejects paragraphs with damaged or unusual text. The page HTML already contains the text of templates
// (pronunciations, converted units), so these are a safety net. A rejected paragraph is skipped and the next
// paragraph of the article is tried; records are never edited by hand.
const qualityFilters = [
  ['empty-or-punctuation-parenthesis', (text) => /\(\s*[,;:.)]/u.test(text)],
  ['punctuation-before-closing-parenthesis', (text) => /[,;:]\s*\)/u.test(text)],
  ['space-before-punctuation', (text) => /\s[,;:.!?](?=\s|$)/u.test(text)],
  ['starts-with-parenthesis', (text) => /^\(/u.test(text)],
  ['article-before-parenthesis', (text) => /^(?:O|A|Os|As|The|An?)\s\(/u.test(text)],
  ['dangling-operator', (text) => /:\s\+\s/u.test(text)],
  ['unbalanced-parentheses', (text) => (text.match(/\(/gu) ?? []).length !== (text.match(/\)/gu) ?? []).length],
  // Wikitext or HTML left in the text, such as {{quote|...}} or <ref>.
  ['wiki-markup', (text) => /[{}<>|]|\[\[|\]\]/u.test(text)],
];
// A formula cannot be turned into plain text without losing its meaning, so paragraphs with one are rejected.
const mathFilter = 'contains-math';

export const qualityIssues = (text) => qualityFilters.filter(([, test]) => test(text)).map(([name]) => name);

// --- HTML extraction -------------------------------------------------------------------------------
const attribute = (node, name) => node.attrs?.find((a) => a.name === name)?.value ?? '';
const classes = (node) => attribute(node, 'class').split(/\s+/u);
/** Elements whose text is not part of the prose: footnote markers, styles, maintenance tags, empty paragraphs. */
const skipped = (node) =>
  ['style', 'script', 'link', 'meta'].includes(node.nodeName) ||
  (node.nodeName === 'sup' && (attribute(node, 'typeof').includes('mw:Extension/ref') || classes(node).some((c) => ['reference', 'mw-ref', 'Inline-Template'].includes(c)))) ||
  classes(node).includes('noprint') ||
  classes(node).includes('mw-empty-elt');

function visibleText(node, found) {
  if (node.nodeName === '#text') return node.value;
  if (skipped(node)) return '';
  if (classes(node).includes('mwe-math-element')) { found.math = true; return ' '; }
  return (node.childNodes ?? []).map((child) => visibleText(child, found)).join('');
}

/** Body paragraphs: non-empty <p> elements that are direct children of a <section>, in document order. */
export function bodyParagraphs(html) {
  const paragraphs = [];
  const walk = (node) => {
    for (const child of node.childNodes ?? []) {
      if (child.nodeName === 'p') {
        if (node.nodeName !== 'section' || skipped(child)) continue;
        const found = { math: false };
        const text = visibleText(child, found).replace(/\s+/gu, ' ').trim();
        if (text) paragraphs.push({ text, math: found.math });
      } else walk(child);
    }
  };
  walk(parse(html));
  return paragraphs;
}

/** Page and revision IDs that the HTML itself declares, to check that the cache holds the expected revision. */
export function declaredIdentity(html) {
  const head = html.slice(0, 4000);
  return {
    pageId: Number(head.match(/<meta property="mw:pageId" content="(\d+)"/u)?.[1]),
    revisionId: Number(head.match(/<html[^>]*\sabout="[^"]*\/revision\/(\d+)"/u)?.[1]),
  };
}

function rejection(paragraph) {
  const words = paragraph.text.split(' ').length;
  if (words < thresholds.minWords || words > thresholds.maxWords || [...paragraph.text].length > thresholds.maxCharacters) return 'length';
  if (paragraph.math) return mathFilter;
  return qualityIssues(paragraph.text)[0] ?? null;
}

/** Records of one article: the first qualifying paragraphs (up to max_passages), or exactly paragraph_indices. */
export function passages(item, html) {
  const records = [];
  const requested = item.paragraph_indices;
  for (const [paragraph_index, paragraph] of bodyParagraphs(html).entries()) {
    if (requested && !requested.includes(paragraph_index)) continue;
    if (rejection(paragraph)) continue;
    const digest = sha(paragraph.text);
    records.push({
      id: `${item.language}:${item.page_id}:${paragraph_index}:${digest.slice(0, 16)}`,
      language: item.language, title: item.title, source_url: revisionUrl(item.language, item.revision_id),
      article_id: String(item.page_id), revision_id: String(item.revision_id), paragraph_index, theme: item.theme,
      text: paragraph.text, text_sha256: digest,
    });
    if (!requested && records.length === item.max_passages) break;
  }
  if (requested && records.length !== requested.length) throw Error(`Requested paragraph missing or rejected: ${item.language}:${item.title}`);
  return records;
}

// --- Selection and sources -------------------------------------------------------------------------
const positiveInteger = (value) => Number.isSafeInteger(value) && value > 0;

export function validateSelection(selection) {
  if (!Array.isArray(selection) || !selection.length) throw Error('Empty selection');
  const titles = new Set();
  const pages = new Set();
  for (const item of selection) {
    const name = `${item.language}:${item.title}`;
    if (!['en', 'pt'].includes(item.language) || typeof item.title !== 'string' || !item.title.trim() || !item.theme || !positiveInteger(item.max_passages)) throw Error(`Invalid selection entry: ${name}`);
    if (item.paragraph_indices && (!Array.isArray(item.paragraph_indices) || !item.paragraph_indices.length || new Set(item.paragraph_indices).size !== item.paragraph_indices.length || item.paragraph_indices.some((i) => !Number.isInteger(i) || i < 0))) throw Error(`Invalid paragraph indices: ${name}`);
    if (!positiveInteger(item.page_id) || !positiveInteger(item.revision_id) || typeof item.revision_timestamp !== 'string' || !/^[0-9a-f]{40}$/u.test(item.revision_sha1 ?? '')) throw Error(`Not pinned (run node resolve_revisions.mjs): ${name}`);
    if (!(Date.parse(item.revision_timestamp) <= Date.parse(cutoff))) throw Error(`Revision after the cutoff ${cutoff}: ${name}`);
    if (titles.has(name)) throw Error(`Duplicate selection: ${name}`);
    if (pages.has(`${item.language}:${item.page_id}`)) throw Error(`Duplicate page: ${name}`);
    titles.add(name);
    pages.add(`${item.language}:${item.page_id}`);
  }
}

/** HTML of a pinned revision: from the local cache, or downloaded once and cached (unless offline). */
async function revisionHtml(item, offline) {
  const file = join(files.cache, `${item.language}-${item.revision_id}.html`);
  let html;
  try {
    html = await readFile(file, 'utf8');
  } catch (error) {
    if (error.code !== 'ENOENT') throw error;
    if (offline) throw Error(`--offline: no cached HTML for ${item.language}:${item.title} (${file})`);
    html = await get(`https://${wikiHost(item.language)}/w/rest.php/v1/revision/${item.revision_id}/html`, { json: false });
    await mkdir(files.cache, { recursive: true });
    await writeFile(file, html, { flag: 'wx' });
  }
  const identity = declaredIdentity(html);
  if (identity.pageId !== item.page_id || identity.revisionId !== item.revision_id) throw Error(`HTML does not match page ${item.page_id} revision ${item.revision_id}: ${file}`);
  return html;
}

async function installedVersion(name) {
  return JSON.parse(await readFile(join(here, 'node_modules', name, 'package.json'), 'utf8')).version;
}

// --- Self-test (hand-written HTML, no Wikipedia text) ------------------------------------------------
function selfTest() {
  const words = (word, count) => Array(count).fill(word).join(' ');
  const html = `<!DOCTYPE html><html about="//example.org/wiki/Special:Redirect/revision/7"><head><meta property="mw:pageId" content="3"/></head><body>`
    + `<section><p>${words('alpha', 80)}<sup typeof="mw:Extension/ref" class="mw-ref reference"><a>[1]</a></sup></p><p class="mw-empty-elt"></p>`
    + `<table><tr><td><p>${words('cell', 80)}</p></td></tr></table><p>${words('beta', 75)} <span class="mwe-math-element">x</span></p>`
    + `<section><p>${words('gamma', 75)}</p><p>${words('short', 5)}</p></section></section></body></html>`;
  const item = { language: 'en', title: 'Fixture', theme: 'test', max_passages: 2, page_id: 3, revision_id: 7, revision_timestamp: '2024-01-01T00:00:00Z', revision_sha1: 'a'.repeat(40) };
  validateSelection([item]);
  const paragraphs = bodyParagraphs(html);
  const records = passages(item, html);
  const checks = [
    paragraphs.length === 4,
    !paragraphs[0].text.includes('[1]'),
    paragraphs[1].math,
    records.length === 2 && records[0].paragraph_index === 0 && records[1].paragraph_index === 2,
    records[0].text_sha256 === sha(records[0].text) && records[0].source_url === 'https://en.wikipedia.org/w/index.php?oldid=7',
    passages({ ...item, paragraph_indices: [2] }, html).length === 1,
    declaredIdentity(html).pageId === 3 && declaredIdentity(html).revisionId === 7,
    qualityIssues('broken {{markup}}').length > 0,
  ];
  let unpinnedRejected = false;
  try { validateSelection([{ ...item, revision_id: undefined }]); } catch { unpinnedRejected = true; }
  if (!checks.every(Boolean) || !unpinnedRejected) throw Error(`Self-test failed: ${JSON.stringify(checks)} ${unpinnedRejected}`);
  console.log('Local extraction, selection and quality filter self-test passed');
}

// --- Generation --------------------------------------------------------------------------------------
async function main() {
  const { values: args } = parseArgs({ options: { 'self-test': { type: 'boolean' }, offline: { type: 'boolean' } } });
  if (args['self-test']) return selfTest();
  for (const file of [files.corpus, files.manifest]) {
    try { await access(file); throw Error(`${file} already exists; move both generated files before regenerating`); }
    catch (error) { if (error.code !== 'ENOENT') throw error; }
  }
  const selectionBytes = await readFile(join(here, 'article_selection.json'));
  const selection = JSON.parse(selectionBytes);
  validateSelection(selection);
  const ordered = ['en', 'pt'].flatMap((language) => selection.filter((item) => item.language === language));
  const all = [];
  const htmlSha256 = {};
  for (const item of ordered) {
    const html = await revisionHtml(item, args.offline);
    htmlSha256[`${item.language}:${item.revision_id}`] = sha(html);
    const records = passages(item, html);
    if (!records.length) throw Error(`No qualifying paragraphs: ${item.language}:${item.title}`);
    all.push(...records);
    console.log(`Selected ${item.language}:${item.title} (${records.length} passages)`);
  }
  const seen = new Set();
  const records = all.filter((r) => !seen.has(r.text_sha256) && seen.add(r.text_sha256));
  const articleKey = (r) => `${r.language}:${r.article_id}`;
  const articles = new Set(records.map(articleKey));
  for (const item of selection) if (!articles.has(`${item.language}:${item.page_id}`)) throw Error(`All passages deduplicated: ${item.language}:${item.title}`);
  const payload = records.map((r) => JSON.stringify(r)).join('\n') + '\n';
  const scriptSha256 = sha(await readFile(fileURLToPath(import.meta.url)));
  const manifest = {
    status: 'candidate-unreviewed', source, snapshot: cutoff, revision: sha(selectionBytes),
    count: records.length, articles: articles.size,
    languages: Object.fromEntries(['en', 'pt'].map((l) => [l, records.filter((r) => r.language === l).length])),
    themes: Object.fromEntries([...new Set(selection.map((x) => x.theme))].map((t) => [t, records.filter((r) => r.theme === t).length])),
    sha256: sha(payload), selection_sha256: sha(selectionBytes), script_sha256: scriptSha256,
    wikipedia_module_sha256: sha(await readFile(join(here, 'wikipedia.mjs'))),
    node: process.version, packages: { parse5: await installedVersion('parse5') },
    endpoint: 'https://{language}.wikipedia.org/w/rest.php/v1/revision/{revision_id}/html',
    revision_rule: `Latest revision at or before ${cutoff} (resolve_revisions.mjs); "revision" is the SHA-256 of article_selection.json, which lists every pinned revision`,
    html_sha256: htmlSha256,
    html_note: 'The server renders the HTML on each request, so a new download can differ byte for byte; regenerate with --offline from raw/ to reproduce the corpus',
    thresholds, quality_filters: [...qualityFilters.map(([name]) => name), mathFilter],
    selection: 'Pinned revisions; en then pt, selection order within each language; body paragraphs (direct <p> children of <section>) in document order; first qualifying paragraphs or explicit indices; exact text deduplication',
    modifications: 'Footnote markers, styles and maintenance tags removed; whitespace normalized',
    license_source: 'CC BY-SA 4.0 (reported by the MediaWiki REST API for each revision)',
    license_terms_of_use: 'Wikimedia Terms of Use section 7: CC BY-SA 4.0 and GFDL for text',
    license_review: 'pending', redistribution: 'not approved; keep local', model_input_review: 'pending',
  };
  await writeFile(files.corpus, payload, { flag: 'wx' });
  await writeFile(files.manifest, JSON.stringify(manifest, null, 2) + '\n', { flag: 'wx' });
  console.log(`Candidate: ${records.length} passages, ${articles.size} articles; SHA-256 ${manifest.sha256}`);
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
