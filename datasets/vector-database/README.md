# Vector Database corpus preparation

Maintainer-only workflow. The application consumes a frozen local JSONL file; it does not download Wikipedia, run Node.js corpus tooling or generate corpus text. The included script is a candidate generator, not a reviewed corpus. Generated corpus text stays on the maintainer's or learner's machine (see Licensing and distribution).

## Source and preparation

Use [Wikimedia Wikipedia](https://huggingface.co/datasets/wikimedia/wikipedia), configurations `20231101.en` and `20231101.pt`. Select an immutable commit SHA from the dataset's Files and versions history; record it. Preserve article URL, title, ID, language, dataset source, snapshot and revision, and any applicable attribution metadata.

## Licensing and distribution

- The application source code keeps its own license (MIT, see `LICENSE-NOTE.md`). That license does not apply to this corpus; third-party datasets have a separate licensing scope.
- Generated corpus directories (`candidate-*/`, `v<N>/`) are listed in `.gitignore`. Use them locally; do not commit or publicly redistribute them until the licensing review is complete and the maintainer explicitly approves redistribution.
- Known discrepancy, unresolved: the Hugging Face dataset card metadata declares `cc-by-sa-3.0` and `gfdl`, while the [Wikimedia Terms of Use](https://foundation.wikimedia.org/wiki/Policy:Terms_of_Use) (section 7) state CC BY-SA 4.0 and GFDL for text. The snapshot date alone is not taken to resolve it, and the corpus is not relicensed automatically.
- Records are excerpts with normalized whitespace, so they are modified from the original articles; the lab's UI shows source attribution and a modification notice for every Wikipedia-derived record.
- Distribution options stay open until the release review: (1) redistribute the validated corpus with its own license and attribution files; or (2) distribute only this script and its configuration, so learners generate the corpus locally. Redistribution approval is a release gate, not a blocker for local implementation. See LAB-004, Scope, "Corpus licensing and distribution".

From repository root in PowerShell (Node.js 24, as in `.nvmrc`; maintainer tooling only):

```powershell
npm --prefix datasets/vector-database install --save-exact hyparquet hyparquet-compressors
$revision = Read-Host 'Paste the full 40-character dataset commit SHA'
node datasets/vector-database/prepare_corpus.mjs --revision $revision --count 100 --output datasets/vector-database/candidate-100
```

Commit the maintainer package.json and generated package-lock.json; ignore node_modules. Parquet range reads avoid intentionally downloading the entire snapshot but may still transfer substantial data; it requires internet and can fail. Script selects one paragraph per article (70–200 whitespace-separated words, <=1400 characters), interleaves English and Portuguese, deduplicates exact text and uses deterministic file and row order (not random sampling). This is not guaranteed topic balance or model token fit. Inspect topic diversity, inappropriate/noisy passages, duplicates, provenance and licensing. Run actual Ollama with the document prefix and `truncate:false` to validate inputs. Unsuitable records are removed only by deterministic filters in the script (recorded in the manifest), then the corpus is regenerated; records are never edited by hand, so the first N records stay identical across sizes. Do not silently truncate. No new inference model is required. The sample is not a statistical representation of Wikipedia.

Once the pilot is approved, repeat with `--count 1000` or `--count 10000` and a new output directory. Reuse pinned revision, package lock; verify that earlier prefixes match byte-for-byte. Freeze the final version locally at `datasets/vector-database/v1/` with `corpus.jsonl` and `manifest.json` (ignored by Git). Add its license and attribution files only if option 1 is approved in the release review; then remove the `v[0-9]*/` rule from `.gitignore` in that same reviewed change. Manifest must contain actual counts, SHA-256, provenance and reviewed status; update after curation. Never silently replace a published corpus version. With option 2, nothing from the corpus is published, and README documents how to reproduce it. If 10k is not feasible, approve smaller maximum through planning/refinement. No embeddings belong in this corpus.

## Application contract

Each line is a JSON object: id, language (`en` or `pt`), title, source_url, article_id, text, text_sha256. Manifest records source and immutable revision. Source identity is stable for a frozen corpus; seed uses ordered prefixes and unique corpus version + source ID + embedding identity. The backend reads only a validated local corpus, from the folder configured as `VectorDatabase:CorpusDirectory` (read-only mount in Compose, see [ADR-007](../../docs/decisions/ADR-007.md)); user input follows the same embedding profile. Corpus version/checksum reported in experiment.

Pilot status: the first pilot, `candidate-100` (revision `b04c8d1ceb2f5cd4588862100d08de323dccfbaa`, Node v24.22.1, SHA-256 `d48fd373…`), was generated on 2026-12-03 and reproduced byte for byte; about a quarter of its records contained text damaged by the source's template removal. The script now rejects such paragraphs with deterministic filters (listed in the script and in the manifest as `quality_filters`, including raw wikitext), records its own SHA-256, the selection thresholds and the hyparquet versions, retries failed reads and follows the paging of the file list. The regenerated pilot is `candidate-100-filtered`: 100 records (50 en, 50 pt), SHA-256 `e4a8537d6d78d223846d46a49df5341edca145a5aaf66013e720c378707c5a0f`, reproduced byte for byte by a second run. It is still `candidate-unreviewed` and keeps a topic bias toward the first articles of the snapshot (mostly titles starting with "A"). All 100 passages were accepted by the model with `truncate:false` (LAB-004 specification, Tests). The app's default corpus folder is `candidate-100-filtered`.
