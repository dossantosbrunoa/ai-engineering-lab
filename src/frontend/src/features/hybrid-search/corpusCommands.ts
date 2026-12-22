// The commands that generate the lab's corpus, shown on the page when it is missing. The corpus is shared with LAB-004
// (datasets/wikipedia, ADR-014), so they are the same as in the repository README ("Wikipedia corpus for LAB-004 and
// LAB-005") and as LAB-004's; a test checks that all three stay identical. Commands are never translated.
export const corpusCommands = {
  install: 'npm --prefix datasets/wikipedia ci',
  generate: 'node datasets/wikipedia/prepare_corpus.mjs',
} as const
