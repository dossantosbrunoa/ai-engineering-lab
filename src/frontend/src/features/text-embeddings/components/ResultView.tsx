import { Info } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { useLocaleFormat } from '../format'
import { previewLength, textFields, type TextEmbeddingsRun } from '../types'

interface ResultViewProps {
  run: TextEmbeddingsRun
  /** True when the texts in the form are different from the ones this result was calculated for. */
  isStale: boolean
}

/**
 * The last successful run: the size, the first values and the last value of each real embedding, then the
 * similarity calculated from them. Everything shown comes from the stored response; the page never calculates
 * anything.
 */
export function ResultView({ run, isStale }: ResultViewProps) {
  const { t } = useTranslation('textEmbeddings')
  const { integer, measured } = useLocaleFormat()
  const { response } = run
  const embeddings = { textA: response.embeddingA, textB: response.embeddingB }
  const similarityLabel = t('results.similarity.label')

  return (
    // On wide screens the result fills the column: the title stays at the top, the similarity at the bottom
    // (in line with the run button) and the two vectors share the space between them.
    <div className="flex flex-col gap-4 lg:flex-1 lg:justify-between" data-result="">
      <div className="space-y-1.5">
        <h3 className="font-medium">{t('results.title')}</h3>
        {isStale ? (
          <p role="status" className="font-medium" data-testid="stale-note">
            {t('results.stale')}
          </p>
        ) : null}
      </div>

      {textFields.map((field) => {
        const vector = embeddings[field]
        const first = vector.slice(0, previewLength)
        const last = vector.length > previewLength ? vector[vector.length - 1] : undefined
        return (
          <section key={field} className="@container space-y-1.5" data-embedding={field}>
            <h4 className="font-medium">
              {t('results.embedding.title', { text: t(`input.${field}`), dimensions: integer(response.dimensions) })}
            </h4>
            {/* Cells of equal width that fill the section: previewLength + 2 = 24 cells (values, ellipsis, last
                value), in 3, 4 or 6 columns depending on the section width, so every row is complete.
                role="list" keeps the list semantics that Safari drops when list markers are hidden. */}
            <ol role="list" className="grid grid-cols-3 gap-1.5 @sm:grid-cols-4 @lg:grid-cols-6">
              {first.map((value, index) => (
                <li key={index} className="rounded-md border border-foreground/40 px-1.5 text-center tabular-nums" data-value="">
                  {measured(value)}
                </li>
              ))}
              {last === undefined ? null : (
                <>
                  <li aria-hidden="true" className="text-center" data-ellipsis="">
                    …
                  </li>
                  {/* Screen readers read the position, so the last value is not taken for the next one. */}
                  <li
                    className="rounded-md border border-foreground/40 px-1.5 text-center tabular-nums"
                    data-value=""
                    data-last-value=""
                  >
                    <span className="sr-only">{t('results.embedding.last', { position: integer(vector.length) })}: </span>
                    {measured(last)}
                  </li>
                </>
              )}
            </ol>
          </section>
        )
      })}

      <div>
        <TooltipProvider delayDuration={150}>
          <span className="inline-flex items-center gap-1.5">
            {similarityLabel}
            <Tooltip>
              <TooltipTrigger asChild>
                <button
                  type="button"
                  aria-label={t('results.similarity.explain')}
                  className="rounded-full text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
                >
                  <Info className="size-4" aria-hidden="true" />
                </button>
              </TooltipTrigger>
              <TooltipContent side="top" className="max-w-xs text-base">
                {t('results.similarity.help')}
              </TooltipContent>
            </Tooltip>
          </span>
        </TooltipProvider>
        <p className="text-3xl font-semibold tabular-nums" data-testid="similarity">
          {measured(response.cosineSimilarity)}
        </p>
      </div>
    </div>
  )
}
