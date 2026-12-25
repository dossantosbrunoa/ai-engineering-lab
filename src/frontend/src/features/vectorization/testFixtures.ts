// Used only by tests; the page never imports this file. The requests and responses in testFixtures.json were
// recorded from the real local API during the LAB-002 implementation. They are not experiment evidence. No
// backend test reads this file: VectorizationUseCaseTests checks the samples' results independently, but not
// every recorded response (for example `noPairs` and `oneWithoutTerms`). Record them again if the algorithm changes.
import recorded from './testFixtures.json'
import type { VectorizationRequest, VectorizationResponse } from './types'

export type FixtureName = keyof typeof recorded

export const fixtures = recorded as unknown as Record<
  FixtureName,
  { request: VectorizationRequest; response: VectorizationResponse }
>
