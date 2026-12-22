// LAB-005: pins every entry of article_selection.json to a Wikipedia revision (run once, then review and commit).
// For each entry without a revision, it looks up the latest revision at or before the cutoff and writes
// page_id, revision_id, revision_timestamp and revision_sha1. Entries that are already pinned are never changed.
// It stops, writing nothing, when a title does not exist, is a redirect or a disambiguation page, has no revision
// before the cutoff, or points to a page that another entry of the same language already uses.
import { readFile, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { cutoff, get, wikiHost } from './wikipedia.mjs';

const file = join(dirname(fileURLToPath(import.meta.url)), 'article_selection.json');
const pinFields = ['page_id', 'revision_id', 'revision_timestamp', 'revision_sha1'];

async function lookUp(language, title) {
  const params = new URLSearchParams({
    action: 'query', format: 'json', formatversion: '2', titles: title, redirects: '1',
    prop: 'revisions|pageprops', ppprop: 'disambiguation',
    rvlimit: '1', rvdir: 'older', rvstart: cutoff, rvprop: 'ids|timestamp|sha1',
  });
  const body = await get(`https://${wikiHost(language)}/w/api.php?${params}`);
  const page = body.query.pages[0];
  if (body.query.redirects?.length) return { problem: `redirects to "${body.query.redirects[0].to}"; use the target title` };
  if (page.missing) return { problem: 'page does not exist' };
  if (page.pageprops?.disambiguation !== undefined) return { problem: 'disambiguation page' };
  if (page.title !== title) return { problem: `title is normalized to "${page.title}"; use that title` };
  if (!page.revisions?.length) return { problem: `no revision at or before ${cutoff}` };
  const [revision] = page.revisions;
  return { page_id: page.pageid, revision_id: revision.revid, revision_timestamp: revision.timestamp, revision_sha1: revision.sha1 };
}

async function main() {
  const selection = JSON.parse(await readFile(file, 'utf8'));
  const problems = [];
  let resolved = 0;
  for (const item of selection) {
    const present = pinFields.filter((field) => item[field] !== undefined);
    if (present.length === pinFields.length) continue;
    if (present.length) { problems.push(`${item.language}:${item.title}: partially pinned (${present.join(', ')})`); continue; }
    const result = await lookUp(item.language, item.title);
    if (result.problem) { problems.push(`${item.language}:${item.title}: ${result.problem}`); continue; }
    Object.assign(item, result);
    resolved++;
    console.log(`Pinned ${item.language}:${item.title} -> revision ${result.revision_id} (${result.revision_timestamp})`);
  }
  const pages = new Map();
  for (const item of selection.filter((x) => x.page_id !== undefined)) {
    const key = `${item.language}:${item.page_id}`;
    if (pages.has(key)) problems.push(`${item.language}:${item.title}: same page as "${pages.get(key)}"`);
    pages.set(key, item.title);
  }
  if (problems.length) throw Error(`Nothing written. Fix these entries:\n${problems.join('\n')}`);
  await writeFile(file, JSON.stringify(selection, null, 2) + '\n');
  console.log(`${resolved} entries pinned; ${selection.length - resolved} were already pinned.`);
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
