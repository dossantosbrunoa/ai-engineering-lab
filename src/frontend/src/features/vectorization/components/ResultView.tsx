import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { useLocaleFormat, useRunLabel } from '../format'
import type { VectorizationRun } from '../types'
import { VectorTable } from './VectorTable'

interface ResultViewProps {
  run: VectorizationRun
  /** True when the form would send something different from what this result shows. */
  isStale: boolean
}

/**
 * The last successful run: its vocabulary and vectors. Everything shown comes from the stored run, never from
 * the form. Its strategy appears only when the result is out of date: otherwise, the form already shows it. It
 * fills its cell of the experiment grid, so when the columns are side by side, the table's frame ends where the
 * buttons end.
 */
export function ResultView({ run, isStale }: ResultViewProps) {
  const { t } = useTranslation('vectorization')
  const { integer } = useLocaleFormat()
  const runLabel = useRunLabel()
  const ids = { heading: useId(), instructions: useId() }
  const { request, response } = run
  const isEmpty = response.vocabulary.length === 0
  // A document has no terms when its whole vector is zero (a weight is zero only when its count is zero).
  const withoutTerms = isEmpty
    ? []
    : response.vectors.flatMap((vector, index) => (vector.every((value) => value === 0) ? [index] : []))

  return (
    <div className="flex grow flex-col gap-3" data-result="">
      <h3 id={ids.heading} className="font-medium">
        {t('results.title')}
      </h3>

      {isStale ? (
        <p role="status" className="font-medium" data-testid="stale-note">
          {t('results.stale', { run: runLabel(request) })}
        </p>
      ) : null}

      {!isEmpty ? (
        <p id={ids.instructions} className="text-muted-foreground">
          {t('results.table.instructions')}
        </p>
      ) : null}

      {/* Focusable, so it can be scrolled with the keyboard. It stays in place when a new result replaces
          the table. The scroll padding keeps a focused term from being hidden under the sticky header.
          Side by side: the frame gets the rest of the height of the cell. Its own content does not change that
          height (h-0), and its small minimum height does not make the cell taller than the inputs. */}
      <div
        role="region"
        aria-label={t('results.region')}
        tabIndex={0}
        data-table-region=""
        className="max-h-96 overflow-auto rounded-md border scroll-pt-14 @min-[52rem]:h-0 @min-[52rem]:max-h-none @min-[52rem]:min-h-24 @min-[52rem]:grow focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        {isEmpty ? (
          <p className="p-3" data-testid="empty-vocabulary">
            {request.ngramSize === null
              ? t('results.emptyVocabulary.words')
              : t('results.emptyVocabulary.ngrams', { size: integer(request.ngramSize) })}
          </p>
        ) : (
          <VectorTable key={run.id} run={run} labelledBy={ids.heading} describedBy={ids.instructions} />
        )}
        {/* Inside the frame, so they do not change its position. */}
        {withoutTerms.map((index) => (
          <p key={index} className="p-2" data-testid="no-terms-note">
            {t('results.noTerms', { number: integer(index + 1) })}
          </p>
        ))}
      </div>
    </div>
  )
}
