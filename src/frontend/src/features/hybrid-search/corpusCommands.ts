// The commands that generate the lab's corpus, shown on the page when it is missing. They are the same as in the
// repository README ("Corpus for LAB-005"); a test checks that both stay identical. Commands are never translated.
export const corpusCommands = {
  install: 'npm --prefix datasets/hybrid-search ci',
  generate: 'node datasets/hybrid-search/prepare_corpus.mjs',
} as const
