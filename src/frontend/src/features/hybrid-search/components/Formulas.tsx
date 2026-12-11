import { useTranslation } from 'react-i18next'
import { useLocaleFormat } from '../format'

// The formulas of the About text, written in MathML and centred on their own line, as LAB-002 does. They use symbols
// only (no example numbers); the fixed values are in the figure and in aboutExamples.json, which a backend test checks.
// No overflow class: a scroll container clipped the tall MathML brackets and showed a scrollbar (refinement of 2026-12-10).

const centred = 'my-3 text-center'

/** IDF = ln(1 + (N − DF + 0.5) / (DF + 0.5)) */
export function IdfFormula() {
  const { setting } = useLocaleFormat()
  const half = setting(0.5)
  return (
    <div className={centred} data-about-formula="idf">
      <math displaystyle="true">
        <mtext>IDF</mtext>
        <mo>=</mo>
        <mtext>ln</mtext>
        <mrow>
          <mo>(</mo>
          <mn>1</mn>
          <mo>+</mo>
          <mfrac>
            <mrow>
              <mi>N</mi>
              <mo>−</mo>
              <mtext>DF</mtext>
              <mo>+</mo>
              <mn>{half}</mn>
            </mrow>
            <mrow>
              <mtext>DF</mtext>
              <mo>+</mo>
              <mn>{half}</mn>
            </mrow>
          </mfrac>
          <mo>)</mo>
        </mrow>
      </math>
    </div>
  )
}

/** word score = IDF × TF / (TF + k1 × (1 − b + b × length / average length)) */
export function WordScoreFormula() {
  const { t } = useTranslation('hybridSearch')
  return (
    <div className={centred} data-about-formula="word-score">
      <math displaystyle="true">
        <mtext>{t('about.formulas.wordScore')}</mtext>
        <mo>=</mo>
        <mtext>IDF</mtext>
        <mo>×</mo>
        <mfrac>
          <mtext>TF</mtext>
          <mrow>
            <mtext>TF</mtext>
            <mo>+</mo>
            <msub>
              <mi>k</mi>
              <mn>1</mn>
            </msub>
            <mo>×</mo>
            <mrow>
              <mo>(</mo>
              <mn>1</mn>
              <mo>−</mo>
              <mi>b</mi>
              <mo>+</mo>
              <mi>b</mi>
              <mo>×</mo>
              <mfrac>
                <mtext>{t('about.formulas.length')}</mtext>
                <mtext>{t('about.formulas.averageLength')}</mtext>
              </mfrac>
              <mo>)</mo>
            </mrow>
          </mrow>
        </mfrac>
      </math>
    </div>
  )
}

/** RRF score = Σ 1 / (60 + position), over the lists where the passage appears. */
export function RrfFormula({ constant }: { constant: number }) {
  const { t } = useTranslation('hybridSearch')
  const { integer } = useLocaleFormat()
  return (
    <div className={centred} data-about-formula="rrf">
      <math displaystyle="true">
        <mtext>{t('about.formulas.rrfScore')}</mtext>
        <mo>=</mo>
        <mo>∑</mo>
        <mfrac>
          <mn>1</mn>
          <mrow>
            <mn>{integer(constant)}</mn>
            <mo>+</mo>
            <mtext>{t('about.formulas.position')}</mtext>
          </mrow>
        </mfrac>
      </math>
    </div>
  )
}
