import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

// Used by the About text (with symbols) and by the TF-IDF figure (with the numbers of one word), so both always
// show the same formulas. A test applies the ones in the text to every word and compares the results with the
// values recorded from the backend.

/** ln((1 + total) / (1 + DF)) + 1 */
export function IdfFormula({ total, df, result }: { total: ReactNode; df: ReactNode; result?: ReactNode }) {
  return (
    <math displaystyle="true">
      <mtext>IDF</mtext>
      <mo>=</mo>
      <mtext>ln</mtext>
      <mrow>
        <mo>(</mo>
        <mfrac>
          <mrow>
            <mn>1</mn>
            <mo>+</mo>
            {total}
          </mrow>
          <mrow>
            <mn>1</mn>
            <mo>+</mo>
            {df}
          </mrow>
        </mfrac>
        <mo>)</mo>
      </mrow>
      <mo>+</mo>
      <mn>1</mn>
      {result}
    </math>
  )
}

/** TF × IDF */
export function WeightFormula({ tf, idf, result }: { tf: ReactNode; idf: ReactNode; result?: ReactNode }) {
  const { t } = useTranslation('vectorization')

  return (
    <math displaystyle="true">
      <mtext>{t('figure.formula.weight')}</mtext>
      <mo>=</mo>
      {tf}
      <mo>×</mo>
      {idf}
      {result}
    </math>
  )
}

/**
 * The part of the About text that explains the TF-IDF formulas, each one on its own line. It has no example
 * values: those are in the figure, which has a label saying that it is a fixed example.
 */
export function TfidfExplanation() {
  const { t } = useTranslation('vectorization')

  return (
    <>
      <div className="text-center" data-about-formula="">
        <IdfFormula total={<mtext>{t('figure.formula.total')}</mtext>} df={<mtext>DF</mtext>} />
      </div>
      <p>{t('about.strategies.tfidf.explanation')}</p>
      <div className="text-center" data-about-formula="">
        <WeightFormula tf={<mtext>TF</mtext>} idf={<mtext>IDF</mtext>} />
      </div>
    </>
  )
}
