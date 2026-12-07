// The commands that generate the lab's corpus, shown on the page when it is missing. They are the same as in the
// repository README ("Corpus for LAB-004"); a test checks that both stay identical. Commands are never translated.
export const corpusCommands = {
  install: 'npm --prefix datasets/vector-database ci',
  generate:
    'node datasets/vector-database/prepare_corpus.mjs --revision b04c8d1ceb2f5cd4588862100d08de323dccfbaa',
} as const
