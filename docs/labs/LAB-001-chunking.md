# LAB-001 — Chunking
Status: proposed, not implemented.

## What you will learn (UI copy)
Chunking means splitting a long text into smaller pieces. An AI application can later search those pieces instead of sending an entire document to a model. Overlap repeats a little text between neighboring chunks so information near a boundary is less likely to be separated.

## The experiment (UI copy)
Paste a document or load the sample. Start with fixed-size chunks of 80 characters and no overlap. Run again with 20 characters of overlap, keeping the same document and size. Look at the number of chunks, repeated text and where sentences are split. Which configuration looks easier to understand? This experiment shows fragmentation, not which configuration produces the best AI answers.

## Scope
Fixed-size, paragraph and sentence strategies (simple documented delimiters, not linguistic perfection). Fixed-size uses explicitly documented character counting convention (e.g. UTF-16 code units); avoid splitting surrogate pairs or document limitation and handle safely. Overlap only applies to fixed-size. Preserve source spans; define whitespace policy. Validate size, overlap (0 <= overlap < size), empty input and reasonable max length. Return chunks with index, content, start/end offsets, size, overlap; summary counts and redundancy. UI table, highlighted overlap, distribution, JSON export and source links. No embeddings or LLM.

## Proposed API
POST /api/labs/chunking/run: text, strategy, chunkSize, overlap. Response: chunks, metrics, strategy/configuration. Validate unsupported values. Specify exact indexing units and error contracts before implementation.

## Acceptance criteria
- Both educational sections visible before controls in en-US and pt-BR; simple language and small example. All controls, errors and reflection questions translated; switching languages preserves input and results. Test both locales and translation parity.
- Editable input, sample dataset, three strategies and valid controls.
- Actual backend output displayed with lengths, offsets, overlap highlights and metrics.
- Empty/error/loading states; no fake results; JSON export.
- Under the Hood references real implementation; experiment questions and limitations.
- Tests cover empty, short, exact boundary, overlap, invalid settings, whitespace, Unicode and deterministic output; API/UI smoke test.

## What you will learn (pt-BR UI copy)
Chunking é dividir um texto longo em pedaços menores. Uma aplicação de IA pode buscar esses pedaços em vez de enviar todo o documento ao modelo. Overlap é a repetição de uma parte do texto entre fragmentos vizinhos, para reduzir a chance de separar informações importantes na divisão.

## The experiment (pt-BR UI copy)
Cole um documento ou carregue o exemplo. Comece com fragmentos de 80 caracteres e sem sobreposição. Repita com 20 caracteres de sobreposição, mantendo o mesmo texto e tamanho. Observe a quantidade de fragmentos, o texto repetido e onde as frases são cortadas. Qual configuração parece mais fácil de entender? Este experimento mostra a fragmentação, não qual configuração gera as melhores respostas de IA.

## Localization
Use the chunking namespace in both locales for all lab copy, including table headings, metric units, strategy names, validation and reflection questions. Preserve original text and raw JSON. Use stable backend error codes and parameters.
