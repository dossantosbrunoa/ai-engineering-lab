# Wikipedia corpus preparation — how to run

The corpus is shared by LAB-004 and LAB-005 ([README](README.md#consumers-and-contract)). Run from the repository root (PowerShell). Node.js 24 or later is required (development computer: Node.js 24.22.1).

```powershell
cd datasets/wikipedia
npm ci
node prepare_corpus.mjs --self-test
node prepare_corpus.mjs
```

- `npm ci` installs `parse5` 7.3.0, the HTML parser, at the version locked in `package-lock.json`.
- `--self-test` checks the extraction, the selection rules and the quality filters on a small hand-written HTML page. It needs no internet.
- `node prepare_corpus.mjs` needs internet the first time. It downloads the HTML of the 200 pinned revisions, one request at a time, into `raw/` (about 90 MB), then writes `corpus.jsonl` and `manifest.json`. No API key or AI model is needed, and no embeddings are created.

To regenerate from the local copies only, with no network access, move `corpus.jsonl` and `manifest.json` aside and run:

```powershell
node prepare_corpus.mjs --offline
```

With the same `raw/` folder, the new `corpus.jsonl` is identical byte for byte. The script never overwrites the generated files. If writing `manifest.json` fails after `corpus.jsonl` was written, move or delete both files before retrying.

## Changing the article selection

1. Edit `article_selection.json`: add the entry with `theme`, `language`, `title` (the exact current title: not a redirect, not a disambiguation page) and `max_passages`, without the pin fields. Optionally set `paragraph_indices`: zero-based positions among the article's body paragraphs, to choose specific qualifying paragraphs.
2. Run `node resolve_revisions.mjs`. It fills `page_id`, `revision_id`, `revision_timestamp` and `revision_sha1` for entries that are not pinned yet, using the latest revision at or before 2025-01-01T00:00:00Z. Pinned entries never change. It writes nothing and lists the problems when a title does not exist, is a redirect or a disambiguation page, or repeats a page.
3. Regenerate the corpus and review the new passages for every consumer listed in the [README](README.md#consumers-and-contract). Record the change in the README and in the specifications of the labs that use the corpus ([LAB-004](../../docs/labs/LAB-004-vector-search.md), [LAB-005](../../docs/labs/LAB-005-hybrid-search.md)).

`corpus.jsonl`, `manifest.json` and `raw/` stay local and are ignored by Git. They contain Wikipedia text, and its redistribution has not been reviewed.
