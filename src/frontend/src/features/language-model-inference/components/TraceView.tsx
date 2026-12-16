import { Info } from 'lucide-react'
import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { Tooltip, TooltipContent, TooltipProvider, TooltipTrigger } from '@/components/ui/tooltip'
import { invisibleMarker, useLocaleFormat } from '../format'
import { TokenText } from './TokenText'
import type { InferenceRun, InferenceStep } from '../types'

/** An info button whose tooltip opens on hover and on keyboard focus. */
export function InfoTip({ topic, children }: { topic: string; children: ReactNode }) {
  const { t } = useTranslation('languageModelInference')
  return (
    <Tooltip>
      <TooltipTrigger asChild>
        <button
          type="button"
          aria-label={t('results.moreInfo', { topic })}
          className="inline-flex rounded-full align-middle text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        >
          <Info className="size-4" aria-hidden="true" />
        </button>
      </TooltipTrigger>
      <TooltipContent side="top" className="max-w-sm text-base">
        {children}
      </TooltipContent>
    </Tooltip>
  )
}

/**
 * A piece of model text: spaces shown as · (LAB-006's convention) and a visible marker when the piece would otherwise
 * be invisible. The raw text is kept as is.
 */
function Piece({ text }: { text: string }) {
  const { t } = useTranslation('languageModelInference')
  const marker = invisibleMarker(text)
  return (
    <>
      {marker ? <span className="text-muted-foreground">{t(`results.markers.${marker}`)}</span> : null}
      <span className="whitespace-pre-wrap">
        <TokenText text={text} />
      </span>
    </>
  )
}

/** True when the step's data is incomplete, so its ranks, bars and remainder are not shown. */
const isIncomplete = (step: InferenceStep) => step.warnings.length > 0

interface TraceViewProps {
  run: InferenceRun
  /** The step shown; kept by the page, so it survives a failed or cancelled run that keeps this result. */
  current: number
  onCurrentChange: (step: number) => void
}

/**
 * The completed run: the text and its continuation, step navigation, the candidates of the current step and a short
 * summary. Everything comes from the stored response; navigation never calls the API and nothing is calculated here.
 */
export function TraceView({ run, current: requested, onCurrentChange: setCurrent }: TraceViewProps) {
  const { t } = useTranslation('languageModelInference')
  const { integer, percent, oneDecimal } = useLocaleFormat()
  const { response } = run
  const { steps } = response
  const current = Math.min(Math.max(requested, 0), Math.max(steps.length - 1, 0))
  const step = steps[current]
  const outsideList = step && !isIncomplete(step) && step.selectedRank === null

  const settings = response.settings
  const selectionLabel = t(response.input.selection === 'greedy' ? 'input.greedy' : 'input.sampling')

  return (
    <TooltipProvider delayDuration={150}>
      <div className="flex flex-col gap-5" data-result="">
        {/* The text and its continuation, first in the column so that it lines up with the input text box: the same
            label style on top, then the box. The original text comes first, then each generated piece. */}
        <div className="space-y-1.5">
          <h3 className="block font-medium">{t('results.title')}</h3>
          <p className="rounded-md border border-input px-3 py-2 leading-loose" data-testid="continuation">
            <span className="sr-only">{t('results.yourText')}: </span>
            <span className="whitespace-pre-wrap" data-testid="input-text">
              {response.input.text}
            </span>
            <span className="sr-only">. {t('results.generated')}: </span>
            {steps.map((item, index) => (
              <span
                key={item.index}
                data-step-piece={index}
                data-current={index === current || undefined}
                // Every piece has a solid border, so the token boundaries are visible; the current one is highlighted.
                className={
                  index === current
                    ? 'mx-px rounded-sm border-2 border-primary bg-primary/10 px-0.5 font-medium'
                    : 'mx-px rounded-sm border border-foreground/70 bg-muted px-0.5'
                }
              >
                {index === current ? <span className="sr-only">({t('results.currentStep')}) </span> : null}
                <Piece text={item.text} />
              </span>
            ))}
          </p>
        </div>

        {!response.model.validated ? (
          <p className="rounded-md border border-foreground/40 p-2" data-testid="unvalidated-model">
            {t('results.unvalidatedModel')}
          </p>
        ) : null}

        {response.traceWarnings.includes('countMismatch') ? (
          <p className="text-muted-foreground" data-testid="count-mismatch">
            {t('results.warnings.countMismatch', {
              counted: integer(response.generatedTokenCount ?? 0),
              steps: integer(steps.length),
            })}
          </p>
        ) : null}

        {step ? (
          <section className="space-y-3" aria-labelledby={`candidates-${run.id}`}>
            <div className="flex flex-wrap items-center gap-3">
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50"
                // aria-disabled instead of disabled keeps the keyboard focus on the button at the first or last step.
                aria-disabled={current === 0}
                onClick={() => {
                  if (!(current === 0)) setCurrent(current - 1)
                }}
              >
                {t('results.previous')}
              </Button>
              <span aria-live="polite" data-testid="step-indicator">
                {t('results.step', { current: integer(current + 1), total: integer(steps.length) })}
              </span>
              <Button
                type="button"
                variant="outline"
                size="sm"
                className="text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50"
                // aria-disabled instead of disabled keeps the keyboard focus on the button at the first or last step.
                aria-disabled={current === steps.length - 1}
                onClick={() => {
                  if (!(current === steps.length - 1)) setCurrent(current + 1)
                }}
              >
                {t('results.next')}
              </Button>
            </div>

            <h4 id={`candidates-${run.id}`} className="flex items-center gap-1.5 font-medium">
              {t('results.candidates')}
              <InfoTip topic={t('results.candidates')}>{t('results.probabilityHelp')}</InfoTip>
            </h4>

            {step.warnings.includes('ambiguousSelection') ? (
              <p className="text-muted-foreground" data-testid="step-warning">
                {t('results.warnings.ambiguousSelection')}
              </p>
            ) : isIncomplete(step) ? (
              <p className="text-muted-foreground" data-testid="step-warning">
                {t('results.warnings.incompleteStep')}
              </p>
            ) : null}

            <ol role="list" className="space-y-2" data-testid="candidates">
              {step.candidates.map((candidate, index) => {
                const chosen = !isIncomplete(step) && step.selectedRank === index
                return (
                  <li key={index} className="grid grid-cols-[minmax(6rem,12rem)_1fr_auto] items-center gap-3" data-chosen={chosen || undefined}>
                    <span className="truncate rounded-md border border-foreground/40 px-2 font-mono">
                      <Piece text={candidate.text} />
                    </span>
                    {isIncomplete(step) ? (
                      <span />
                    ) : (
                      <span className="h-3 rounded-sm bg-muted" aria-hidden="true">
                        <span
                          className={`block h-3 rounded-sm ${chosen ? 'bg-primary' : 'bg-foreground/50'}`}
                          style={{ width: `${Math.min(100, candidate.probability * 100)}%` }}
                        />
                      </span>
                    )}
                    <span className="tabular-nums">
                      {isIncomplete(step) ? null : percent(candidate.probability)}
                      {chosen ? <strong className="ml-2">{t('results.chosen')}</strong> : null}
                    </span>
                  </li>
                )
              })}
            </ol>

            {outsideList ? (
              <p className="flex flex-wrap items-center gap-3" data-testid="chosen-outside">
                <span className="rounded-md border border-foreground/40 px-2 font-mono">
                  <Piece text={step.text} />
                </span>
                <strong>{t('results.chosenOutside')}</strong>
                <span className="tabular-nums">{percent(step.probability)}</span>
              </p>
            ) : null}

            {!isIncomplete(step) && step.otherProbability !== null ? (
              <p className="flex items-center gap-1.5" data-testid="other-tokens">
                {t('results.otherTokens')}: <span className="tabular-nums">{percent(step.otherProbability)}</span>
                <InfoTip topic={t('results.otherTokens')}>{t('results.otherTokensHelp')}</InfoTip>
              </p>
            ) : null}
          </section>
        ) : (
          <p className="text-muted-foreground" data-testid="no-steps">
            {t('results.noSteps')}
          </p>
        )}

        {/* Run summary. */}
        <dl className="grid gap-x-4 gap-y-1.5 sm:grid-cols-[auto_1fr]" data-testid="summary">
          <dt className="font-medium">{t('results.stop.label')}</dt>
          <dd className="flex items-center gap-1.5" data-testid="stop-reason">
            {response.stopReason === 'unknown'
              ? t('results.stop.unknown', { reason: response.reportedStopReason ?? '—' })
              : t(`results.stop.${response.stopReason}`)}
            {response.stopReason === 'stop' ? <InfoTip topic={t('results.stop.label')}>{t('results.stop.stopHelp')}</InfoTip> : null}
          </dd>

          <dt className="font-medium">{t('results.newTokens')}</dt>
          <dd className="flex items-center gap-1.5">
            {response.generatedTokenCount === null ? t('results.notReported') : integer(response.generatedTokenCount)}
            <InfoTip topic={t('results.newTokens')}>{t('results.countHelp')}</InfoTip>
          </dd>

          <dt className="font-medium">{t('results.promptTokens')}</dt>
          <dd>{response.promptTokenCount === null ? t('results.notReported') : integer(response.promptTokenCount)}</dd>

          <dt className="font-medium">{t('results.durationLabel')}</dt>
          <dd className="flex items-center gap-1.5" data-testid="duration">
            {response.totalDurationSeconds === null
              ? t('results.notReported')
              : t('results.seconds', { seconds: oneDecimal(response.totalDurationSeconds) })}
            <InfoTip topic={t('results.durationLabel')}>
              {t('results.durationHelp', {
                load: response.loadDurationSeconds === null ? '—' : oneDecimal(response.loadDurationSeconds),
              })}
            </InfoTip>
          </dd>

          <dt className="font-medium">{t('results.settings')}</dt>
          <dd className="flex flex-wrap items-center gap-1.5" data-testid="settings-used">
            {t('results.settingsValue', {
              selection: selectionLabel,
              temperature: oneDecimal(settings.temperature),
              maxNewTokens: integer(settings.maxNewTokens),
            })}
            {response.input.selection === 'sampling' ? <> · {t('results.settingsSeed', { seed: String(settings.seed) })}</> : null}
            <InfoTip topic={t('input.fixedOptionsLabel')}>{t('input.fixedOptions')}</InfoTip>
          </dd>

          <dt className="font-medium">{t('results.modelLabel')}</dt>
          <dd data-testid="model">
            {t('results.modelValue', { tag: response.model.tag, digest: response.model.digest?.slice(0, 12) ?? '—' })}
          </dd>
        </dl>
      </div>
    </TooltipProvider>
  )
}
