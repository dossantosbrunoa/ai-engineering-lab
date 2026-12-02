import { useId, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'

/**
 * Every lab passes already-translated content (from its own i18n namespace).
 * The layout owns the order of the page so the educational text ("About this lab")
 * always appears before the controls, as required by CLAUDE.md:
 * title → subtitle → About this lab (no heading, no card) → Experiment card → Under the hood card.
 *
 * All body text (subtitle, About text and the text inside both cards) uses one size, `text-base`.
 * Only headings and the highlighted value of a summary metric are larger.
 */
export interface LabLayoutProps {
  title: ReactNode
  /**
   * One sentence right below the title: the practical question the lab answers, in plain words.
   * It comes before the About text, so it must not use terms that only the About text explains.
   */
  subtitle: ReactNode
  /**
   * "About this lab": one continuous text in three parts, shown right after the title with no
   * heading and no card. The same structure is used by every lab (CLAUDE.md, ADR-003). A string is
   * rendered as one paragraph; other content (for example a paragraph followed by a bullet list, or an
   * example figure) is rendered as given.
   */
  about: {
    /** Why the lab is useful, its goal and what the concept is; alternatives may follow as a bullet list with bold names. */
    introduction: ReactNode
    /** Where it is used in the flow of an AI application, explained with a concrete example. */
    usage: ReactNode
    /** Conclusion: the trade-off, what to try and what the lab cannot prove; when useful, what is missing and what comes next. */
    conclusion: ReactNode
  }
  /** Everything the learner needs to run the experiment: input, settings, results and their states. */
  experiment: ReactNode
  /** Whether results come from the real implementation or are illustrative. Only simulations have a visible label. */
  resultKind: 'measured' | 'simulated'
  /** References to the backend source files that implement the lab. */
  underTheHood: ReactNode
}

/**
 * A card whose inner text lines up with the body text above it: on medium screens and up the card
 * extends outward by exactly its padding plus its 1px border. On small screens it stays inside the page
 * margin so there is no horizontal scroll.
 */
function LabCard({ title, children }: { title: ReactNode; children: ReactNode }) {
  const headingId = useId()

  return (
    <section
      aria-labelledby={headingId}
      className="space-y-4 rounded-xl border bg-card p-5 text-base leading-relaxed shadow-sm md:-mx-[calc(1.25rem+1px)]"
    >
      <h2 id={headingId} className="text-xl font-semibold">
        {title}
      </h2>
      {children}
    </section>
  )
}

export function LabLayout(props: LabLayoutProps) {
  const { t } = useTranslation()

  return (
    <article className="space-y-6">
      <header className="space-y-2">
        <h1 className="text-3xl font-bold tracking-tight">{props.title}</h1>
        <p className="text-base text-muted-foreground" data-testid="lab-subtitle">
          {props.subtitle}
        </p>
      </header>

      {/* One continuous text (introduction, usage, conclusion) before any control. No visible heading
          and no card; the accessible name keeps it reachable as a region for screen readers. */}
      <section
        aria-label={t('labLayout.sections.about')}
        className="max-w-4xl space-y-4 text-base leading-relaxed"
        data-testid="lab-about-text"
      >
        {(['introduction', 'usage', 'conclusion'] as const).map((part) => {
          const content = props.about[part]
          return (
            <div key={part} data-about-part={part} className="space-y-2">
              {typeof content === 'string' ? <p>{content}</p> : content}
            </div>
          )
        })}
      </section>

      <LabCard title={t('labLayout.sections.experiment')}>
        {/* Real results have no label: a result without a label is real (CLAUDE.md, ADR-003). */}
        {props.resultKind === 'simulated' ? (
          <p className="text-muted-foreground" data-result-kind="simulated">
            {t('labLayout.resultKind.simulated')}
          </p>
        ) : null}
        {props.experiment}
      </LabCard>

      <LabCard title={t('labLayout.sections.underTheHood')}>{props.underTheHood}</LabCard>
    </article>
  )
}
