import { useId, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

/**
 * Every lab passes already-translated content (from its own i18n namespace).
 * The layout owns the order of sections so the educational explanation always
 * appears before the controls, as required by CLAUDE.md.
 */
export interface LabLayoutProps {
  title: ReactNode
  summary?: ReactNode
  /** "What you will learn": the concept in everyday words, why it matters and a small example. */
  learn: {
    concept: ReactNode
    whyItMatters: ReactNode
    example: ReactNode
  }
  /** "The experiment": the question, what to change, what to observe and what it cannot prove. */
  experiment: {
    question: ReactNode
    whatToChange: ReactNode
    whatToObserve: ReactNode
    limitations: ReactNode
  }
  input: ReactNode
  configuration: ReactNode
  results: ReactNode
  /** Whether results come from the real implementation or are illustrative. */
  resultKind: 'measured' | 'simulated'
  /** References to the actual source files that implement the lab. */
  underTheHood: ReactNode
  questions: ReactNode
}

function LabSection({ title, children, className }: { title: ReactNode; children: ReactNode; className?: string }) {
  const headingId = useId()

  return (
    <section aria-labelledby={headingId} className={`space-y-3 rounded-xl border p-5 ${className ?? ''}`}>
      <h2 id={headingId} className="text-xl font-semibold">
        {title}
      </h2>
      {children}
    </section>
  )
}

function Item({ label, children }: { label: ReactNode; children: ReactNode }) {
  return (
    <div>
      <dt className="font-medium">{label}</dt>
      <dd className="text-muted-foreground">{children}</dd>
    </div>
  )
}

export function LabLayout(props: LabLayoutProps) {
  const { t } = useTranslation()

  return (
    <article className="space-y-6">
      <header className="space-y-2">
        <h1 className="text-3xl font-bold tracking-tight">{props.title}</h1>
        {props.summary ? <p className="text-lg text-muted-foreground">{props.summary}</p> : null}
      </header>

      <LabSection title={t('labLayout.sections.learn')} className="bg-muted/40">
        <dl className="space-y-3">
          <Item label={t('labLayout.learn.concept')}>{props.learn.concept}</Item>
          <Item label={t('labLayout.learn.whyItMatters')}>{props.learn.whyItMatters}</Item>
          <Item label={t('labLayout.learn.example')}>{props.learn.example}</Item>
        </dl>
      </LabSection>

      <LabSection title={t('labLayout.sections.experiment')} className="bg-muted/40">
        <dl className="space-y-3">
          <Item label={t('labLayout.experiment.question')}>{props.experiment.question}</Item>
          <Item label={t('labLayout.experiment.whatToChange')}>{props.experiment.whatToChange}</Item>
          <Item label={t('labLayout.experiment.whatToObserve')}>{props.experiment.whatToObserve}</Item>
          <Item label={t('labLayout.experiment.limitations')}>{props.experiment.limitations}</Item>
        </dl>
      </LabSection>

      <LabSection title={t('labLayout.sections.input')}>{props.input}</LabSection>
      <LabSection title={t('labLayout.sections.configuration')}>{props.configuration}</LabSection>

      <LabSection title={t('labLayout.sections.results')}>
        <p className="rounded-md border border-dashed px-3 py-2 text-sm" data-result-kind={props.resultKind}>
          {t(`labLayout.resultKind.${props.resultKind}`)}
        </p>
        {props.results}
      </LabSection>

      <LabSection title={t('labLayout.sections.underTheHood')}>{props.underTheHood}</LabSection>
      <LabSection title={t('labLayout.sections.questions')}>{props.questions}</LabSection>
    </article>
  )
}
