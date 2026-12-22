import { useTranslation } from 'react-i18next'
import { aboutExamples } from '../aboutExamples'
import { invisibleMarker, useLocaleFormat } from '../format'
import { spaceMarker, TokenText } from './TokenText'

type Language = 'en-US' | 'pt-BR'

/** Model text with its spaces shown as · (LAB-006's convention); it is raw data, never translated. */
function ModelText({ text }: { text: string }) {
  const { t } = useTranslation('languageModelInference')
  const marker = invisibleMarker(text)
  return (
    <span className="rounded-sm border border-foreground/60 bg-background px-1 font-mono whitespace-pre-wrap">
      {marker ? t(`results.markers.${marker}`) : <TokenText text={text} />}
    </span>
  )
}

function FixedExampleLabel() {
  const { t } = useTranslation('languageModelInference')
  return (
    <p>
      <strong>{t('figures.fixedExample')}</strong>
    </p>
  )
}

/** A token inside a sentence of the figures, with its spaces shown as · (display only). */
const shown = (text: string) => text.replaceAll(' ', spaceMarker)

// The same frame as the figures of the other labs.
const figureClass = 'my-3 space-y-3 rounded-md border p-4'

/** A downward arrow between the stages of the inference-path figure; decorative only. */
function StageArrow() {
  return (
    <p className="text-center text-muted-foreground" aria-hidden="true">
      ↓
    </p>
  )
}

/**
 * The inference path, from a question to its answer: tokens and IDs, the rows of the embedding table, the vectors
 * after the last layer, the scores and probabilities for the first token of the answer, the selection, and the answer
 * growing one token at a time. Only the tokens and IDs are real; every number is made up and labelled as such.
 */
export function InferencePathFigure({ language }: { language: Language }) {
  const { t } = useTranslation('languageModelInference')
  const { percent, integer, oneDecimal, twoDecimals } = useLocaleFormat()
  const path = aboutExamples[language].path
  const last = path.tokens.length - 1
  const chosen = path.candidates[0]!
  const separator = t('figures.path.vectorSeparator')
  // Only the first made-up numbers are shown; "…" stands for the rest of the vector.
  const vector = (numbers: number[]) => `[${[...numbers.map(twoDecimals), '…'].join(separator)}]`

  return (
    <figure className={figureClass} data-about-figure="path">
      <p>
        <strong>{t('figures.path.label')}</strong>
      </p>
      <p>{t('figures.path.illustrative')}</p>
      <p>{t('figures.spaceNote')}</p>

      <section className="space-y-2" data-path-stage="tokens">
        <p className="font-medium">{t('figures.path.stageTokens')}</p>
        <p>
          {t('figures.path.question')}: <span className="font-mono whitespace-pre-wrap">{path.question}</span>
        </p>
        <ol role="list" className="flex flex-wrap gap-2">
          {path.tokens.map((token, index) => (
            <li key={index} className="flex flex-col items-center gap-1" data-path-token={index}>
              <ModelText text={token.text} />
              <span className="text-muted-foreground tabular-nums">{t('figures.path.id', { id: String(token.id) })}</span>
            </li>
          ))}
        </ol>
      </section>
      <StageArrow />

      <section className="space-y-2" data-path-stage="layers">
        <p className="font-medium">{t('figures.path.stageLayers')}</p>
        <table className="w-full border-collapse text-left">
          <thead>
            <tr className="border-b">
              <th scope="col" className="py-1 pr-3 font-medium">{t('figures.path.token')}</th>
              <th scope="col" className="py-1 pr-3 font-medium">{t('figures.path.embeddingRow')}</th>
              <th scope="col" className="py-1 pr-3 font-medium">{t('figures.path.layers')}</th>
              <th scope="col" className="py-1 font-medium">{t('figures.path.lastLayer')}</th>
            </tr>
          </thead>
          <tbody>
            {path.tokens.map((token, index) => (
              <tr
                key={index}
                className={index === last ? 'border-2 border-primary bg-primary/10' : 'border-b'}
                data-path-last={index === last || undefined}
              >
                <td className="py-1 pr-3">
                  <ModelText text={token.text} />
                </td>
                <td className="py-1 pr-3 font-mono tabular-nums">{vector(token.embeddingRow)}</td>
                <td className="py-1 pr-3 text-muted-foreground">
                  <span aria-hidden="true">→</span>
                  <span className="sr-only">{t('figures.path.layers')}</span>
                </td>
                <td className="py-1 font-mono tabular-nums">
                  {vector(token.lastLayer)}
                  {index === last ? <strong className="ml-2 font-sans">{t('figures.path.used')}</strong> : null}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <p>{t('figures.path.lastOnly', { token: shown(path.tokens[last]!.text) })}</p>
      </section>
      <StageArrow />

      <section className="space-y-2" data-path-stage="scores">
        <p className="font-medium">{t('figures.path.stageScores')}</p>
        <table className="border-collapse text-left">
          <thead>
            <tr className="border-b">
              <th scope="col" className="py-1 pr-6 font-medium">{t('figures.path.candidate')}</th>
              <th scope="col" className="py-1 pr-6 font-medium">{t('figures.path.logit')}</th>
              <th scope="col" className="py-1 font-medium">{t('figures.path.probability')}</th>
            </tr>
          </thead>
          <tbody>
            {path.candidates.map((candidate, index) => (
              <tr key={index} className="border-b" data-path-candidate={index}>
                <td className="py-1 pr-6">
                  <ModelText text={candidate.text} />
                </td>
                <td className="py-1 pr-6 tabular-nums">{oneDecimal(candidate.logit)}</td>
                <td className="py-1 tabular-nums">{percent(candidate.probability)}</td>
              </tr>
            ))}
            <tr className="text-muted-foreground">
              <td className="py-1 pr-6">{t('figures.path.otherTokens')}</td>
              <td className="py-1 pr-6">…</td>
              <td className="py-1 tabular-nums">{percent(path.otherProbability)}</td>
            </tr>
          </tbody>
        </table>
      </section>
      <StageArrow />

      <section className="space-y-2" data-path-stage="selection">
        <p className="font-medium">{t('figures.path.stageSelection', { token: shown(chosen.text) })}</p>
      </section>
      <StageArrow />

      <section className="space-y-2" data-path-stage="answer">
        <p className="font-medium">{t('figures.path.stageAnswer')}</p>
        <ol role="list" className="space-y-1">
          {path.answerSteps.map((step, index) => {
            const before = path.answerSteps
              .slice(0, index)
              .map((item) => item.text ?? '')
              .join('')
            return (
              <li key={index} className="grid grid-cols-[6rem_1fr_auto] items-center gap-3" data-path-answer-step={index}>
                <span>{t('figures.step', { number: integer(index + 1) })}</span>
                <span className="flex flex-wrap items-center gap-2 whitespace-pre-wrap">
                  {/* The question in its own dashed box, so the gap after it is not read as a token. */}
                  <span className="rounded-sm border border-dashed border-foreground/50 px-1 font-mono text-muted-foreground">
                    <span className="sr-only">{t('figures.path.question')}: </span>
                    {path.question}
                  </span>
                  <span>
                    <span className="sr-only">{t('figures.path.answerSoFar')}: </span>
                    <span className="font-mono">{before}</span>
                    <span className="sr-only">{t('figures.path.newToken')}: </span>
                    {step.text === null ? (
                      <span className="rounded-sm border-2 border-primary bg-primary/10 px-1">{t('figures.path.end')}</span>
                    ) : (
                      <span className="rounded-sm border-2 border-primary bg-primary/10 font-mono">
                        <TokenText text={step.text} />
                      </span>
                    )}
                  </span>
                </span>
                <span className="tabular-nums">
                  <span className="sr-only">{t('figures.path.chosenProbability')}: </span>
                  {percent(step.probability)}
                </span>
              </li>
            )
          })}
        </ol>
        <p className="font-medium" data-testid="path-answer">
          {t('figures.path.answer', { answer: path.answer })}
        </p>
      </section>
      <figcaption>{t('figures.path.caption')}</figcaption>
    </figure>
  )
}

/**
 * Greedy selection in two steps: the text so far, the five candidates with their probabilities and "Other tokens",
 * and the most likely candidate marked as chosen and added to the text.
 */
export function GreedyFigure({ language }: { language: Language }) {
  const { t } = useTranslation('languageModelInference')
  const { percent, integer } = useLocaleFormat()
  const example = aboutExamples[language]

  return (
    <figure className={figureClass} data-about-figure="greedy">
      <FixedExampleLabel />
      <div className="grid gap-4 lg:grid-cols-2">
        {example.steps.map((step, index) => {
          const before = example.text + example.steps.slice(0, index).map((item) => item.text).join('')
          return (
            <section key={index} className="space-y-2" data-figure-step={index}>
              <p className="font-medium">{t('figures.step', { number: integer(index + 1) })}</p>
              <p>
                {t('figures.textSoFar')}: <span className="font-mono whitespace-pre-wrap">{before}</span>
              </p>
              <ol role="list" className="space-y-1">
                {step.candidates.map((candidate, rank) => (
                  <li key={rank} className="grid grid-cols-[6rem_1fr_auto] items-center gap-2" data-chosen={rank === 0 || undefined}>
                    <ModelText text={candidate.text} />
                    <span className="h-3 rounded-sm bg-muted" aria-hidden="true">
                      <span
                        className={`block h-3 rounded-sm ${rank === 0 ? 'bg-primary' : 'bg-foreground/50'}`}
                        style={{ width: `${candidate.probability * 100}%` }}
                      />
                    </span>
                    <span className="tabular-nums">
                      {percent(candidate.probability)}
                      {rank === 0 ? <strong className="ml-2">{t('figures.chosen')}</strong> : null}
                    </span>
                  </li>
                ))}
                <li className="grid grid-cols-[6rem_1fr_auto] items-center gap-2 text-muted-foreground">
                  <span>{t('figures.otherTokens')}</span>
                  <span />
                  <span className="tabular-nums">{percent(step.otherProbability)}</span>
                </li>
              </ol>
              <p>
                {t('figures.added')}: <span className="font-mono whitespace-pre-wrap">{before}</span>
                <span className="rounded-sm border-2 border-primary bg-primary/10 font-mono whitespace-pre-wrap">
                  <TokenText text={step.text} />
                </span>
              </p>
            </section>
          )
        })}
      </div>
      <figcaption>{t('figures.greedyCaption')}</figcaption>
    </figure>
  )
}

/**
 * Sampling: the first step's candidates as one strip, each segment as wide as its probability, plus "Other tokens".
 * The marker shows where an illustrative draw lands; it is not a sampled result.
 */
export function SamplingFigure({ language }: { language: Language }) {
  const { t } = useTranslation('languageModelInference')
  const { percent, integer } = useLocaleFormat()
  const example = aboutExamples[language]
  const step = example.steps[0]!
  const drawn = example.sampledCandidate
  const drawnCandidate = step.candidates[drawn]!

  return (
    <figure className={figureClass} data-about-figure="sampling">
      <FixedExampleLabel />
      <p>
        {t('figures.textSoFar')}: <span className="font-mono whitespace-pre-wrap">{example.text}</span>
      </p>
      {/* The strip repeats the numbered list below it, so it is hidden from screen readers. */}
      <div aria-hidden="true">
        <div className="flex h-10 overflow-hidden rounded-md border border-foreground/60">
          {step.candidates.map((candidate, index) => (
            <span
              key={index}
              className={`flex items-center justify-center border-r border-foreground/60 ${
                index === drawn ? 'bg-primary text-primary-foreground' : index % 2 === 0 ? 'bg-foreground/25' : 'bg-foreground/10'
              }`}
              style={{ width: `${candidate.probability * 100}%` }}
              data-strip-segment={index}
            >
              {candidate.probability >= 0.06 ? integer(index + 1) : ''}
            </span>
          ))}
          <span className="flex flex-1 items-center justify-center bg-muted text-muted-foreground">{t('figures.otherTokens')}</span>
        </div>
        <div className="relative h-6">
          <span
            className="absolute -translate-x-1/2 font-medium"
            style={{
              left: `${(step.candidates.slice(0, drawn).reduce((sum, item) => sum + item.probability, 0) + drawnCandidate.probability / 2) * 100}%`,
            }}
          >
            ▲ {t('figures.drawMarker')}
          </span>
        </div>
      </div>
      <ol role="list" className="flex flex-wrap gap-x-5 gap-y-1">
        {step.candidates.map((candidate, index) => (
          <li key={index} className="inline-flex items-center gap-1.5" data-drawn={index === drawn || undefined}>
            <span className="font-medium">{integer(index + 1)}</span>
            <ModelText text={candidate.text} />
            <span className="tabular-nums">{percent(candidate.probability)}</span>
          </li>
        ))}
        <li className="inline-flex items-center gap-1.5 text-muted-foreground">
          {t('figures.otherTokens')} <span className="tabular-nums">{percent(step.otherProbability)}</span>
        </li>
      </ol>
      <p className="font-medium" data-testid="illustrative-draw">
        {t('figures.illustrativeDraw', { number: integer(drawn + 1), token: shown(drawnCandidate.text) })}
      </p>
      <figcaption>{t('figures.samplingCaption')}</figcaption>
    </figure>
  )
}
