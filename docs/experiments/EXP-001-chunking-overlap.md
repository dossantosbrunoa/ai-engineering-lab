# EXP-001 — Overlap

## Status

**Executed on 2026-11-26** (14:40 UTC) against the real LAB-001 API, on one fixed text. Results below are measured; the boundary analysis is computed by the experiment script from the raw API responses (see [Metrics](#metrics)). Not published.

## Related lab

[LAB-001 Introduction to Chunking](../labs/LAB-001-chunking.md), fixed-size strategy. Run after the sixth `/review-lab` (2026-11-26: no high- or medium-severity findings). The lab's manual browser check of the Run button focus is still recorded as pending in the lab specification; it does not affect the API used here.

## Research question

For the same text and the same chunk size, how does overlap change the number of chunks, the repeated characters, the text volume increase and what happens to words cut at a chunk boundary?

## Hypothesis

Overlap may preserve text near the cut points (a word cut at the end of one chunk appears whole at the start of the next) while increasing repeated text.

Grounding (checked 2026-11-26): Microsoft Learn, *Chunk Documents*, says that "overlapping a small amount of text between chunks can help maintain continuity and context" and that an overlap "duplicates a small amount of content in each chunk". It gives "10-15%" as an example and suggests starting with "an initial overlap of 25%". This experiment does not test "context" for an AI model; it only looks at the text that ends up in each chunk.

## Dataset and versions

- Dataset: `datasets/chunking/sample.txt`, 354 UTF-16 code units, LF line endings, 3 paragraphs (95, 141 and 113 characters), English.
- Code: commit `3c0cc93aae0fc5fa8e026394709b4098e8d6c46c` (branch `feat/add-chunking-class`).
- API: `POST http://127.0.0.1:5080/api/labs/chunking/run`, started with `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http`.
- Tools: .NET SDK 10.0.402, Node.js v24.22.1, Windows 11.

## Configurations

One variable changes: the overlap. Everything else is fixed.

| Run | Strategy | Chunk size | Overlap | Overlap as share of chunk size |
|---|---|---|---|---|
| 1 | fixed | 80 | 0 | 0 % |
| 2 | fixed | 80 | 10 | 12.5 % |
| 3 | fixed | 80 | 20 | 25 % |

## Metrics

From the API response (the same values the lab shows):
- **Chunks** (`chunkCount`), **Total chunk length** (`totalChunkLength`), **Repeated characters** (`repeatedLength`), **Cuts inside words** (`midWordCuts`: chunks that *end* inside a word).
- **Text volume increase** = `(totalChunkLength − textLength) / textLength`, the same formula as the lab.

Computed by the experiment script (`EXP-001/run.mjs`), not shown by the lab:
- **Cut word whole in the next chunk:** for each chunk that ends inside a word, whether the next chunk contains that whole word.
- **Chunks that start inside a word:** chunks whose first character continues a word from the previous text (same letter-or-digit rule as the backend).

## Raw results

Raw responses, saved by the script and identical across two runs (byte-for-byte):
- [response-size80-overlap0.json](EXP-001/response-size80-overlap0.json)
- [response-size80-overlap10.json](EXP-001/response-size80-overlap10.json)
- [response-size80-overlap20.json](EXP-001/response-size80-overlap20.json)

Script output (one line per run). `chunk` is the API `index`, counted from 0; the boundary examples below number chunks from 1, as the UI does.

```text
{"chunkSize":80,"overlap":0,"chunkCount":5,"textLength":354,"totalChunkLength":354,"repeatedLength":0,"volumeIncrease":0,"midWordCuts":1,"boundaries":[{"chunk":0,"cutAt":80,"word":"order","wholeInNextChunk":false}],"startsMidWord":[{"chunk":1,"startsAt":80,"beginning":"r is confirm"}]}
{"chunkSize":80,"overlap":10,"chunkCount":5,"textLength":354,"totalChunkLength":394,"repeatedLength":40,"volumeIncrease":0.113,"midWordCuts":3,"boundaries":[{"chunk":0,"cutAt":80,"word":"order","wholeInNextChunk":true},{"chunk":1,"cutAt":150,"word":"the","wholeInNextChunk":true},{"chunk":3,"cutAt":290,"word":"OpenTelemetry","wholeInNextChunk":true}],"startsMidWord":[{"chunk":1,"startsAt":70,"beginning":"er an order "},{"chunk":3,"startsAt":210,"beginning":"oved to a de"},{"chunk":4,"startsAt":280,"beginning":"e. OpenTelem"}]}
{"chunkSize":80,"overlap":20,"chunkCount":6,"textLength":354,"totalChunkLength":454,"repeatedLength":100,"volumeIncrease":0.2825,"midWordCuts":3,"boundaries":[{"chunk":0,"cutAt":80,"word":"order","wholeInNextChunk":true},{"chunk":2,"cutAt":200,"word":"before","wholeInNextChunk":true},{"chunk":3,"cutAt":260,"word":"its","wholeInNextChunk":true}],"startsMidWord":[{"chunk":2,"startsAt":120,"beginning":"sumes the ev"},{"chunk":3,"startsAt":180,"beginning":"ges are retr"},{"chunk":5,"startsAt":300,"beginning":"lects traces"}]}
```

Summary:

| Overlap | Chunks | Total chunk length | Repeated characters | Text volume increase | Cuts inside words (chunk ends) | Cut word whole in next chunk | Chunks starting inside a word |
|---|---|---|---|---|---|---|---|
| 0 | 5 | 354 | 0 | 0.0 % | 1 | 0 of 1 | 1 |
| 10 | 5 | 394 | 40 | 11.3 % | 3 | 3 of 3 | 3 |
| 20 | 6 | 454 | 100 | 28.2 % | 3 | 3 of 3 | 3 |

Boundary examples (chunk content from the raw responses):
- Overlap 0: chunk 1 ends `…after an orde` and chunk 2 starts `r is confirmed.` The word "order" is in no chunk as a whole.
- Overlap 10: chunk 1 ends `…after an orde`; chunk 2 starts `er an order is confirmed.`, so "order" appears whole in chunk 2, but chunk 2 now starts with the fragment `er` (from "after").
- Overlap 20: chunk 1 ends `…after an orde`; chunk 2 starts ` event after an order is confirmed.`, which keeps "after" and "order" whole. Chunk 3 starts with `sumes` (from "consumes").

## Findings

These findings come from one short English text and one chunk size; they are observations of this run, not general rules.

1. **Repeated text grows with overlap.** Repeated characters were 0, 40 and 100, and the text volume increased by 0.0 %, 11.3 % and 28.2 %. In these runs the repeated characters equal the overlap times the number of chunk boundaries (10 × 4 and 20 × 5), because the sample has no emoji, so no boundary is moved.
2. **The number of chunks changed only at the larger overlap** (5, 5, 6). A small overlap can leave the count unchanged.
3. **Words cut at the end of a chunk appeared whole in the next chunk with overlap.** With overlap 0 the only cut word ("order") was in no chunk as a whole. With overlap 10 and 20, each of the 3 words cut at a chunk end was whole in the next chunk.
4. **The lab's "Cuts inside words" went up, not down, with overlap** (1, 3, 3), because the cut points move and land inside other words. That count does not check the next chunk, so it alone would suggest that overlap made boundaries worse.
5. **Overlap moved partial words to the start of chunks.** 1, 3 and 3 chunks started inside a word (for example `er an order…`, `sumes the event…`). Overlap did not remove partial words; it made sure the word cut at the end was also present whole, next to a new fragment at the start.

Against the hypothesis: in this run, overlap kept the text near each cut point available as whole words in the next chunk, at the cost of 11.3 % or 28.2 % more text. Whether that helps an AI application answer better was not measured.

## Limitations

- One text (354 characters, English prose), one chunk size (80) and three overlaps; no variation across texts, languages or sizes.
- Counting is in characters (UTF-16 code units), not tokens; real applications often measure chunks in tokens.
- "Whole in the next chunk" and "starts inside a word" are simple letter-or-digit rules, not language analysis; a cut before a separate accent mark or emoji would not be detected (see the lab's Limitations).
- No retrieval, embedding or answer quality was measured, so nothing here says which overlap is better for an AI application. No configuration is universally better.
- Processing time was not measured.

Open questions for later labs: does overlap change which chunks are retrieved for a question, and at what cost in storage and processing?

## Sources

- Microsoft Learn, *Chunk Documents* (Azure AI Search): <https://learn.microsoft.com/en-us/azure/search/vector-search-how-to-chunk-documents>, checked 2026-11-26. Supports: overlap "can help maintain continuity and context"; it "duplicates a small amount of content in each chunk"; "10-15%" as an example and "an initial overlap of 25%" as a starting point; its own example table shows more chunks with overlap (172 with overlap 0, 216 with overlap 200, length 1000).
- The quotes were found on the page during the LAB-001 reviews on 2026-11-25 and 2026-11-26 (see the [LAB-001 References](../labs/LAB-001-chunking.md#references)).

## Reproduction

1. From the repository root, start the API: `dotnet run --project src/backend/AiEngineeringLab.Api --launch-profile http` (listens on `http://127.0.0.1:5080`).
2. In another terminal, from the repository root: `node docs/experiments/EXP-001/run.mjs`. It sends the three requests, overwrites the three `response-*.json` files and prints one summary line per run. The output should match [Raw results](#raw-results).
3. To see the same runs in the UI, follow the [LAB-001 reproduction steps](../labs/LAB-001-chunking.md#reproduction) with overlap 0, 10 and 20; the summary cards show the API metrics. The boundary analysis is only in the script output.

## Publication

Not published.
