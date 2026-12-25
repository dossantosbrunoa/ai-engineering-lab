# Wikipedia corpus

The project's one corpus of Wikipedia passages, shared by every lab that uses Wikipedia articles and meant to be reused by later labs and other solutions of the project ([ADR-014](../../docs/decisions/ADR-014.md)). It was created for [LAB-005 Hybrid Search](../../docs/labs/LAB-005-hybrid-search.md) in `datasets/hybrid-search`, and moved here unchanged on 2026-12-22, when [LAB-004 Vector Search](../../docs/labs/LAB-004-vector-search.md) stopped using its own corpus (10,000 passages from a Hugging Face snapshot) and started using this one.

Status: the corpus is generated locally from pinned Wikipedia revisions. The maintainer accepted the passages and the example searches on 2026-12-09; the distribution was decided by the maintainer on 2026-12-11, as for LAB-004: nothing from the corpus is redistributed; only the scripts and the pinned article selection are distributed, and each learner generates the corpus locally. How to run: [SETUP.md](SETUP.md).

## Consumers and contract

| Consumer | What it reads | Since |
| --- | --- | --- |
| LAB-004 Vector Search (`VectorSearch:CorpusDirectory`) | `corpus.jsonl` and `manifest.json`; of each record, `id`, `language`, `title`, `source_url`, `article_id`, `text` and `text_sha256` (other fields are ignored). It loads every record. | 2026-12-22 |
| LAB-005 Hybrid Search (`HybridSearch:CorpusDirectory`) | `corpus.jsonl`, all ten fields of each record (`id`, `language`, `title`, `source_url`, `article_id`, `revision_id`, `paragraph_index`, `theme`, `text`, `text_sha256`); of `manifest.json`, `sha256`, `source`, `snapshot`, `revision` and `count`; and `evaluation_queries.json`. It refuses the corpus when a `theme` is not one of the ten subjects of `article_selection.json`, a `language` is not `en` or `pt`, or it has fewer than 20 records. It loads every record. | 2026-12-09 |

The consumers share the code that reads both files and checks `corpus.jsonl` against the SHA-256 in `manifest.json` (`CorpusFiles`). Each one keeps its own reader and validation of the records. The rules that keep the corpus safe to share:

- **Stable record format.** A consumer may rely on the fields listed in [Files](#files). Adding a field is allowed; renaming or removing one, or changing its meaning, needs a maintainer decision and an update of every consumer.
- **No silent replacement.** Any change to the article selection, the extraction rules or the scripts' output gives a new corpus SHA-256. Each consumer's stored data records the SHA-256 it was loaded from, so a database loaded from another version is refused (`CORPUS_MISMATCH`) instead of being mixed.
- **Changes are reviewed for every consumer.** Before a new corpus version, check what each consumer in the table depends on, for example LAB-005's example searches, which name passages by ID, and the educational texts of both labs, which describe the collection (573 passages, ten subjects).
- **A new consumer** reads the same folder through its own configuration, is added to this table and to [ADR-014](../../docs/decisions/ADR-014.md), and never writes to the folder.

## Source

Each article is pinned to one **revision**: one saved version of a Wikipedia page, with a permanent ID. The pinned revision is the latest one at or before **2025-01-01T00:00:00Z**. `article_selection.json` lists, for every article, the page ID, revision ID, timestamp and SHA-1 that `resolve_revisions.mjs` found. `prepare_corpus.mjs` downloads the HTML of exactly those revisions from the MediaWiki REST API (`https://{language}.wikipedia.org/w/rest.php/v1/revision/{revision_id}/html`), one request at a time, with an informative User-Agent, as Wikimedia asks of scripts.

The server renders this HTML again on each request, so two downloads of the same revision can differ byte for byte. In a check on 2026-12-09, two downloads of the same revision were different files but gave the same paragraphs. The downloaded copies in `raw/` are therefore the reference: regenerating with `--offline` from them gives the same `corpus.jsonl`. Whether a new download months later still gives the same paragraphs has not been verified. A difference would show up as a different corpus SHA-256, never as a silent replacement.

License: the MediaWiki REST API reports CC BY-SA 4.0 for the revisions, and the Wikimedia Terms of Use (section 7) license text under CC BY-SA 4.0 and GFDL. Each record keeps a permanent link to its revision (`source_url`) for attribution. The generated files are not redistributed (decided by the maintainer on 2026-12-11, as for LAB-004: nothing from the corpus is redistributed; only the scripts and the pinned article selection are distributed, and each learner generates the corpus locally).

### Why not the Hugging Face snapshot

The first plan reused LAB-004's source, the Hugging Face dataset `wikimedia/wikipedia` (`20231101.en` and `20231101.pt`, revision `b04c8d1ceb2f5cd4588862100d08de323dccfbaa`). On 2026-12-08 the earlier script stopped because 56 English and 14 Portuguese titles were reported missing. On 2026-12-09 an independent scan read the `id` and `title` columns of all 41 English files: 6,407,814 rows, the total the Hugging Face API reports. None of the 56 titles was there, also when letter case is ignored. Neither were the page IDs of Earth (9228) and Energy (9649), which the Wikipedia API confirms. The scan handled the server's rate limits (HTTP 429) by waiting and checked the row count of every file. The old script read correctly, but the snapshot does not contain those articles. Other users report the same gap in the dataset's [discussion #59](https://huggingface.co/datasets/wikimedia/wikipedia/discussions/59). The cause is not documented there. LAB-004 kept its snapshot until 2026-12-22 ([ADR-014](../../docs/decisions/ADR-014.md)).

## Selection

Ten subjects (themes), ten articles per theme in each language: 100 English and 100 Portuguese articles. Comparable themes are used in both languages, without assuming that the articles say the same things. From each article, the first qualifying body paragraphs are taken (`max_passages`: 3), unchanged except for the removal of footnote markers and extra whitespace. A paragraph qualifies when it has 70 to 200 words and at most 1,400 characters, contains no formula and passes the quality filters in `prepare_corpus.mjs`. Articles with fewer qualifying paragraphs give fewer passages. The corpus has a variable count, recorded below and in `manifest.json`.

Changes to the first title list, approved by the maintainer on 2026-12-09, after checking each title with the prototype of this tool:

- Replaced because the title did not exist, was a disambiguation page, or repeated another entry's page after a redirect:
  - English: Population → World population; Deadlock → Deadlock (computer science); Motor → Heat engine.
  - Portuguese: Mutex → Programação concorrente; Sistema fabril → Produção em massa; Motor térmico → Máquina térmica; Bomba (hidráulica) → Bomba hidráulica.
- Replaced because the article had no qualifying paragraph (all paragraphs under 70 words) — Portuguese: Semáforo (computação) → Inanição (computação); Alavanca → Compressor; Turbina → Turbina a vapor; Análise de regressão → Regressão linear.
- Redirects replaced by their target title, so the selection does not depend on redirects:
  - English: Mutex → Lock (computer science); Concurrency (computer science) → Concurrent computing; Mean → Average.
  - Portuguese: Lista de países e territórios por área → Lista de Estados por área territorial; Multithreading → Multitarefa; Neptuno (planeta) → Netuno; Baleia → Misticetos; Máquina a vapor → Motor a vapor; História econômica → História do pensamento económico; Energia hidrelétrica → Energia hidráulica; Geração de energia elétrica → Geração de eletricidade; Quantidade de movimento → Momento linear; Elemento químico → Elemento (química).
- Kept with fewer than three passages: articles with only one or two qualifying paragraphs (maintainer's decision).

Some replacements change the concept: Misticetos (baleen whales) instead of whales in general, and História do pensamento económico instead of economic history. There is no Portuguese article about the lever with a qualifying paragraph, so the lever is only covered in English.

## Generated corpus

Generated on 2026-12-09 on the development computer (Windows 11, Node.js 24.22.1, `parse5` 7.3.0):

- **573 passages from 200 articles**: 298 English and 275 Portuguese. 181 articles give 3 passages, 11 give 2 and 8 give 1.
- Passages per subject (English / Portuguese): geography 28 / 28, computer science 30 / 25, astronomy 30 / 30, biology 30 / 29, history 30 / 29, energy 30 / 30, physics 30 / 27, chemistry 30 / 24, mathematics 30 / 26, engineering 30 / 27.
- `corpus.jsonl` SHA-256: `350fa3f999b8701db9522c71f33941b124c038f121da8fdf7be1198228b42430`. `article_selection.json` SHA-256 (the manifest's `revision`): `b9d780336cc0ebd14e82b67d72c0a2cf50ff7007674be412b49fd9a9b6598330`.
- Reproduction: a second generation with `--offline`, from the same `raw/` folder (200 files, about 93 MB), gave a byte-identical `corpus.jsonl`. The 573 passage texts were also identical to those of the prototype run earlier the same day, whose HTML was downloaded separately.
- During the first run, one connection dropped while a page was arriving. The script now retries that case, and the run was completed from the pages already cached.

The maintainer reviewed and accepted the passages on 2026-12-09, and every passage fits the embedding model (step 2 of the specification's verification: 573 of 573 embedded with `truncate: false`). Not done yet: the license review and a new download on another day.

## Files

- `article_selection.json` (versioned): theme, language, exact title, `max_passages`, optional `paragraph_indices`, and the pinned `page_id`, `revision_id`, `revision_timestamp`, `revision_sha1`.
- `resolve_revisions.mjs` (versioned): pins entries that have no revision yet.
- `prepare_corpus.mjs`, `wikipedia.mjs`, `package.json`, `package-lock.json` (versioned): generation, with `parse5` as the only dependency.
- `raw/` (local, ignored): one HTML file per pinned revision.
- `corpus.jsonl` (local, ignored): one passage per line with `id` (`{language}:{page_id}:{paragraph_index}:{first 16 hex characters of the text SHA-256}`), `language`, `title`, `source_url` (permanent revision link), `article_id` (Wikipedia page ID), `revision_id`, `paragraph_index` (position among the article's body paragraphs), `theme`, `text` and `text_sha256`. No embeddings.
- `manifest.json` (local, ignored): `source` (`wikipedia-revisions`), `snapshot` (the cutoff), `revision` (SHA-256 of `article_selection.json`, which lists every pinned revision), counts, corpus SHA-256, script and selection hashes, the SHA-256 of each HTML file, thresholds, filters, Node.js and `parse5` versions, license notes and review status.
- `evaluation_queries.json` (versioned): LAB-005's example searches and their judgments, by passage ID, without Wikipedia text (see [Example searches](#example-searches)).

The backend reads only validated files, through the read-only mount of [ADR-007](../../docs/decisions/ADR-007.md). No downloads happen at runtime.

## Example searches

Used by LAB-005 only. `evaluation_queries.json` holds the 20 example searches (10 per language, chosen by the specification's category quotas) and the project's relevance judgments, by passage ID. Claude proposed them and judged every passage of each example's subject, in both languages; the maintainer reviewed and accepted them on 2026-12-09. The second judging step of the specification (pooling the passages that the three methods list in their first 20) was waived by the maintainer on 2026-12-11, so a relevant passage of another subject counts as not relevant. As a result, precision can only be lower than or equal to its value with a complete judgment, recall can be higher or lower, and a method that lists relevant passages of other subjects (for example, lexical search through a shared name) is penalized more than a method that stays within the subject. The judgments are the project's, not ground truth.
