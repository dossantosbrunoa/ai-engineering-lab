import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { normalizeLanguage } from '@/i18n/languages'
import { aboutExamples, exampleLetters, type AboutExample } from '../aboutExamples'
import { useLocaleFormat } from '../format'
import type { Strategy } from '../types'
import { IdfFormula, WeightFormula } from './TfidfFormulas'

// Two equal halves side by side when the figure itself has at least 52rem (832px); otherwise, one below the
// other. With less space, the widest table (N-grams in Portuguese) would not fit in half of the box. All
// the figures use the same limit.
const halvesClass = 'grid @min-[52rem]:grid-cols-2'
// The line between the halves: horizontal when one is below the other, vertical when they are side by side.
const halfClass =
  'flex min-w-0 justify-center py-3 not-first:border-t @min-[52rem]:not-first:border-t-0 @min-[52rem]:not-first:border-l'

/** Shows only the letter of a document; screen readers say its full name, for example "Document A". */
function DocumentLetter({ document }: { document: number }) {
  const { t } = useTranslation('vectorization')
  const letter = exampleLetters[document]

  return (
    <>
      <span aria-hidden="true">{letter}</span>
      <span className="sr-only">{t('figure.document', { letter })}</span>
    </>
  )
}

/** Each document already split into terms. A border shows where each term ends, because n-grams contain spaces. */
function SplitDocuments({ terms }: { terms: string[][] }) {
  const { t } = useTranslation('vectorization')
  const titleId = useId()

  return (
    // As tall as its half. The title stays at the top, on the same line as the title of the vectors, and the
    // documents are in the middle of the space below it.
    <div className="flex max-w-full flex-col">
      <p id={titleId} className="text-center font-medium">
        {t('figure.documents')}
      </p>
      <ul aria-labelledby={titleId} className="mt-1 flex grow flex-col justify-center gap-2">
        {terms.map((documentTerms, document) => (
          <li key={document} className="flex items-start gap-2" data-figure-document={exampleLetters[document]}>
            {/* A fixed width, because A, B and C are not equally wide and would move the terms. */}
            <span className="w-3 shrink-0 font-medium">
              <DocumentLetter document={document} />
            </span>
            {/* Fills the rest of the row, so only the terms are centered and the letters stay aligned. */}
            <ul className="flex grow flex-wrap justify-center gap-1.5">
              {documentTerms.map((term, position) => (
                <li key={position} className="rounded-md border border-foreground/40 px-1.5 font-mono">
                  {term}
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ul>
    </div>
  )
}

/**
 * The vectors, in the same orientation as the result table. A border around each column shows one vector.
 * For TF-IDF, the IDF column has no border, because IDF is used to calculate the weights but is not part of
 * any vector.
 */
function Vectors({ example, strategyName }: { example: AboutExample; strategyName: string }) {
  const { t } = useTranslation('vectorization')
  const { integer, weight } = useLocaleFormat()
  const { strategy, vocabulary, vectors, inverseDocumentFrequencies: idf } = example.response
  const format = strategy === 'tfidf' ? weight : integer
  const last = vocabulary.length - 1
  // Larger spaces only when the figure itself is wide (@lg, a container query). The screen width is not enough:
  // on a tablet, the side menu leaves little space for the figure. The small spaces let every table fit on a phone.
  const cellClass = 'px-0.5 py-0.5 text-center tabular-nums @lg:py-1.5'
  // The term and IDF columns are only as wide as their content.
  const fitClass = 'w-px whitespace-nowrap'
  // Every vector is 72px wide in a wide figure, for all strategies. In a narrow figure, it is 44px for counts and
  // 54px for weights, which have more digits. The width is on the content, because browsers can treat the width
  // of a table cell as a suggestion; the cell adds 4px of padding and 4px of borders.
  const valueClass = `inline-block @lg:w-16 ${strategy === 'tfidf' ? 'w-11.5' : 'w-9'}`

  return (
    <div className="max-w-full" data-figure-vectors="">
      <p className="text-center font-medium">{t('figure.vectors')}</p>
      {/* Separate borders, so there is a space between one vector and the next. They also add this space at both
          ends of the table; the negative margin removes it there, so the table lines up with the figure's content. */}
      <div className="-mx-0.5 mt-1 @lg:-mx-2.5">
        <table
          aria-label={t('figure.vectorsTable', { strategy: strategyName })}
          className="border-separate border-spacing-x-0.5 border-spacing-y-0 @lg:border-spacing-x-2.5"
        >
          <thead>
            <tr>
              <th scope="col" className={`${fitClass} px-0.5 text-center font-medium`}>
                {t('figure.headers.term')}
              </th>
              {idf !== null ? (
                <th scope="col" className={`${fitClass} px-0.5 text-center font-medium`}>
                  {t('figure.headers.idf')}
                </th>
              ) : null}
              {vectors.map((_, document) => (
                <th key={document} scope="col" className="px-0.5 text-center font-medium">
                  <span className={valueClass}>
                    <DocumentLetter document={document} />
                  </span>
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {vocabulary.map((term, position) => (
              <tr key={term}>
                <th scope="row" className={`${fitClass} px-0.5 py-0.5 text-center font-mono font-normal @lg:py-1.5`}>
                  {term}
                </th>
                {idf !== null ? (
                  <td className={`${fitClass} ${cellClass}`} data-figure-idf="">
                    {weight(idf[position]!)}
                  </td>
                ) : null}
                {vectors.map((vector, document) => {
                  const value = vector[position]!
                  return (
                    <td
                      key={document}
                      data-figure-value=""
                      className={[
                        cellClass,
                        'border-x-2 border-foreground/60',
                        position === 0 ? 'rounded-t-md border-t-2' : '',
                        position === last ? 'rounded-b-md border-b-2' : '',
                        // The same neutral emphasis as in the result table: weight as well as color.
                        value === 0 ? 'text-muted-foreground' : 'font-semibold',
                      ].join(' ')}
                    >
                      <span className={valueClass}>{format(value)}</span>
                    </td>
                  )
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}

/** Document C has a repeated word and a word found in no other document, so it shows the effect of TF and of IDF. */
const formulaDocument = 2

/**
 * The IDF and weight of each word in Document C, step by step. Each value and its meaning are on one line. The
 * general formulas are in the text before the figure. Every number comes from the recorded example: the page
 * only shows them and calculates nothing.
 */
function CalculationExamples({ example }: { example: AboutExample }) {
  const { t } = useTranslation('vectorization')
  const { integer, weight } = useLocaleFormat()
  const titleId = useId()
  const { vocabulary, vectors, termCounts, documentFrequencies, inverseDocumentFrequencies, metrics } = example.response
  if (termCounts === null || documentFrequencies === null || inverseDocumentFrequencies === null) return null

  const total = integer(metrics.documentCount)

  return (
    <>
      <p id={titleId} className="border-y px-2 py-1.5 text-center font-medium">
        {t('figure.formula.title')}
      </p>
      <ul aria-labelledby={titleId} className={halvesClass} data-figure-halves="" data-figure-examples="">
        {vocabulary.map((term, position) => {
          const count = termCounts[formulaDocument]![position]!
          if (count === 0) return null
          const idf = inverseDocumentFrequencies[position]!
          const df = integer(documentFrequencies[position]!)
          const values = [
            { name: 'TF', value: integer(count), meaning: t('figure.formula.tfMeaning') },
            { name: 'DF', value: df, meaning: t('figure.formula.dfMeaning') },
            { name: t('figure.formula.total'), value: total, meaning: t('figure.formula.totalMeaning') },
          ]
          return (
            <li key={term} className={`${halfClass} px-3`}>
              <div>
                <p className="text-center font-medium">
                  {t('figure.formula.example', { term, letter: exampleLetters[formulaDocument] })}
                </p>
                <dl className="mt-1">
                  {values.map(({ name, value, meaning }) => (
                    <div key={name} className="grid grid-cols-[5rem_1fr] gap-x-2">
                      <dt className="whitespace-nowrap">
                        {name} = {value}
                      </dt>
                      <dd className="text-muted-foreground">{meaning}</dd>
                    </div>
                  ))}
                </dl>
                <div className="mt-2">
                  <IdfFormula
                    total={<mn>{total}</mn>}
                    df={<mn>{df}</mn>}
                    result={
                      <>
                        {/* "=" only for an exact value; the others are rounded for display. */}
                        <mo>{Number.isInteger(idf) ? '=' : '≈'}</mo>
                        <mn>{weight(idf)}</mn>
                      </>
                    }
                  />
                </div>
                <div className="mt-1">
                  <WeightFormula
                    tf={<mn>{integer(count)}</mn>}
                    idf={<mn>{weight(idf)}</mn>}
                    result={
                      <>
                        <mo>=</mo>
                        <mn>{weight(vectors[formulaDocument]![position]!)}</mn>
                      </>
                    }
                  />
                </div>
              </div>
            </li>
          )
        })}
      </ul>
    </>
  )
}

/**
 * A fixed example of what one strategy does. A box divides it in half: the documents split into terms on the
 * left, and the final vectors on the right (or below, when there is not enough space). TF-IDF also calculates
 * the weights of two words step by step. It is not a result of the experiment, and its label says so. It is
 * made of real text, lists, a table and MathML, so it can be translated, and it has nothing to focus.
 */
export function AboutFigure({ strategy }: { strategy: Strategy }) {
  const { t, i18n } = useTranslation('vectorization')
  const labelId = useId()
  const language = normalizeLanguage(i18n.resolvedLanguage ?? i18n.language)
  const example = aboutExamples[language][strategy]
  const strategyName = t(`config.strategy.options.${strategy}.label`)

  return (
    // On phones the figure also uses the space of the list indent, so the vectors fit without scrolling.
    <figure
      aria-labelledby={labelId}
      data-figure={strategy}
      className="@container -ml-5 space-y-3 rounded-lg border bg-card p-3 sm:ml-0 sm:p-4"
    >
      <p id={labelId} className="text-muted-foreground">
        {t('figure.label', { strategy: strategyName })}
      </p>
      {/* In narrow figures, the box uses part of the card's padding, so every table fits inside its borders. */}
      <div className="-mx-1.5 rounded-md border @lg:mx-0" data-figure-box="">
        <div className={halvesClass} data-figure-halves="">
          <div className={`${halfClass} px-3`}>
            <SplitDocuments terms={example.terms} />
          </div>
          <div className={`${halfClass} px-1`}>
            <Vectors example={example} strategyName={strategyName} />
          </div>
        </div>
        {strategy === 'tfidf' ? <CalculationExamples example={example} /> : null}
      </div>
      <figcaption>{t(`about.strategies.${strategy}.caption`)}</figcaption>
    </figure>
  )
}
