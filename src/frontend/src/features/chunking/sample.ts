// The sample is bundled at build time from datasets/, its single source of truth (ADR-005).
// Loading it never calls the API; only "Run" does.
import sampleText from '@datasets/chunking/sample.txt?raw'

export const samplePath = 'datasets/chunking/sample.txt'
export { sampleText }
