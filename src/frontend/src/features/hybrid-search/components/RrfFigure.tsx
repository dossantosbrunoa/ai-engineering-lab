import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { aboutExamples } from '../aboutExamples'
import { useLocaleFormat } from '../format'

/**
 * The fixed RRF example of the About text: the lexical and vector lists in two narrow columns, and the combined list in
 * a wide one, where each passage's position, letter and RRF score, written as a sum of 1/(60 + position), fit on one
 * line when there is room (on a very narrow screen the sum moves below, whole). Every value comes from aboutExamples.json, which a backend test checks with the lab's own fusion; the page
 * calculates nothing. Real text at the body size, on the white background of the other labs' figures; the three
 * lists stack on a phone. The letters A to D stay unchanged in both languages.
 */
export function RrfFigure() {
  const { t } = useTranslation('hybridSearch')
  const { integer, measured } = useLocaleFormat()
  const { rrf } = aboutExamples
  const labelId = useId()
  const descriptionId = useId()
  // The description for screen readers is built from the same data as the visible lists.
  const description = t('figure.description', {
    lexical: rrf.lexical.join(', '),
    vector: rrf.vector.join(', '),
    combined: rrf.combined.map((item) => item.id).join(', '),
  })
  const position = (index: number) => <span className="text-muted-foreground tabular-nums whitespace-nowrap">{t('figure.position', { position: integer(index + 1) })}</span>

  const list = (title: string, ids: string[], testId: string) => (
    <div className="space-y-1" data-testid={testId}>
      <p className="font-semibold">{title}</p>
      <ol className="space-y-1">
        {ids.map((id, index) => (
          <li key={id} className="flex gap-2 rounded-md border px-3 py-1" data-figure-item={id}>
            {position(index)}
            <span className="font-semibold">{id}</span>
          </li>
        ))}
      </ol>
    </div>
  )

  return (
    // The visible label ("Fixed example…") names the figure for screen readers too; the description adds the lists.
    <figure
      className="mt-3 space-y-3 rounded-lg border bg-card p-3 sm:p-4"
      aria-labelledby={labelId}
      aria-describedby={descriptionId}
      data-testid="rrf-figure"
    >
      <figcaption id={labelId} className="text-muted-foreground">
        {t('figure.label')}
      </figcaption>
      <p id={descriptionId} className="sr-only">
        {description}
      </p>
      <div className="grid gap-4 sm:grid-cols-[1fr_1fr_2fr]">
        {list(t('figure.lexical'), rrf.lexical, 'figure-lexical')}
        {list(t('figure.vector'), rrf.vector, 'figure-vector')}
        <div className="min-w-0 space-y-1" data-testid="figure-combined">
          <p className="font-semibold">{t('figure.combined')}</p>
          <ol className="space-y-1">
            {rrf.combined.map((item, index) => (
              // No scroll area (it could become a keyboard stop inside the figure): on a narrow screen the sum wraps as a
              // whole below the position and the letter (refinement of 2026-12-10).
              <li key={item.id} className="flex flex-wrap gap-x-2 rounded-md border px-3 py-1" data-figure-item={item.id}>
                {position(index)}
                <span className="font-semibold">{item.id}</span>
                <span className="tabular-nums whitespace-nowrap" data-figure-sum="">
                  {item.denominators.map((denominator) => `1/${integer(denominator)}`).join(' + ')} ≈ {measured(item.score)}
                </span>
              </li>
            ))}
          </ol>
        </div>
      </div>
    </figure>
  )
}
