// Shared settings and HTTP access for the LAB-005 corpus tools (resolve_revisions.mjs, prepare_corpus.mjs).
// Wikimedia asks scripts for an informative User-Agent with contact information and for serial requests.

/** Every article is pinned to its latest revision at or before this moment. */
export const cutoff = '2025-01-01T00:00:00Z';
export const source = 'wikipedia-revisions';
export const userAgent = `ai-engineering-lab-corpus/0.6 (https://github.com/dossantosbrunoa/ai-engineering-lab) node/${process.versions.node}`;
export const wikiHost = (language) => `${language}.wikipedia.org`;
export const revisionUrl = (language, revisionId) => `https://${wikiHost(language)}/w/index.php?oldid=${revisionId}`;

const sleep = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

/**
 * GET with retries for rate limits, server errors and dropped connections (exponential back-off, honouring Retry-After).
 * Requests are always made one at a time by the callers.
 */
export async function get(url, { json = true } = {}) {
  for (let attempt = 0; ; attempt++) {
    let response;
    let body;
    try {
      response = await fetch(url, { headers: { 'User-Agent': userAgent }, signal: AbortSignal.timeout(60000) });
      // The body is read inside the try: a connection can also drop while the body is arriving.
      if (response.ok) body = json ? await response.json() : await response.text();
    } catch (error) {
      if (attempt === 4) throw error;
      console.warn(`Retrying ${url} after: ${error.cause?.code ?? error.message}`);
      await sleep(5000 * 2 ** attempt);
      continue;
    }
    if (response.ok) return body;
    if (![429, 500, 502, 503, 504].includes(response.status) || attempt === 4) throw Error(`HTTP ${response.status}: ${url}`);
    const wait = Number(response.headers.get('retry-after')) || 5 * 2 ** attempt;
    console.warn(`HTTP ${response.status}; retrying in ${wait}s: ${url}`);
    await sleep(wait * 1000);
  }
}
