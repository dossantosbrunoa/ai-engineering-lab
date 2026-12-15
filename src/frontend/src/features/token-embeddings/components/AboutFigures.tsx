import { useId, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import type { SupportedLanguage } from '@/i18n/languages'
import { aboutExamples, dimension, lastId, type AboutExample } from '../aboutExamples'
import { useLocaleFormat } from '../format'
import { TokenText } from './TokenText'

// The two figures of the About text. Their tokens, IDs, positions and the size of the table come from
// aboutExamples.json, which a backend test checks with the lab's tokenizer and the model's config. They show no
// measured vector values: vectors are written with symbols (x₁, a₁, b₁…), not numbers. Every word is real HTML text at
// the body size; both figures stack on a phone; nothing here can receive focus. The weights of the attention figure are
// illustrative, and the figure says so: this lab does not measure attention.

function useExample(): AboutExample {
  const { i18n } = useTranslation('tokenEmbeddings')
  const language = (i18n.resolvedLanguage ?? i18n.language) as SupportedLanguage
  return aboutExamples[language] ?? aboutExamples['en-US']
}

type ChipKind = 'plain' | 'target' | 'later'

const chipStyles: Record<ChipKind, string> = {
  plain: 'border-slate-400 bg-white',
  // Not colour alone: the target has a thicker border and bold text.
  target: 'border-2 border-indigo-700 bg-indigo-50 font-semibold',
  later: 'border-dashed border-slate-400 bg-slate-50 text-muted-foreground',
}

function Chip({ value, kind = 'plain' }: { value: string; kind?: ChipKind }) {
  return (
    <code className={`inline-block rounded-sm border px-1 font-mono text-slate-900 ${chipStyles[kind]}`} data-chip={kind}>
      <TokenText value={value} />
    </code>
  )
}

function Chips({ tokens, target, children }: { tokens: string[]; target?: number; children?: ReactNode }) {
  return (
    <span className="flex flex-wrap items-center gap-1">
      {tokens.map((token, index) => (
        <Chip key={index} value={token} kind={index === target ? 'target' : target !== undefined && index > target ? 'later' : 'plain'} />
      ))}
      {children}
    </span>
  )
}

const subscriptDigits = '₀₁₂₃₄₅₆₇₈₉'
const subscript = (value: number) => Array.from(String(value), (digit) => subscriptDigits[Number(digit)]).join('')

/** A vector written with symbols, for example [x₁, x₂, …, x₁₀₂₄]: the figure never shows real or invented numbers. */
const symbolic = (letter: string) => `[${letter}${subscript(1)}, ${letter}${subscript(2)}, …, ${letter}${subscript(dimension)}]`
const unnamed = '[…]'

function Vector({ text, highlight = false }: { text: string; highlight?: boolean }) {
  return <span className={`font-mono whitespace-nowrap ${highlight ? 'font-semibold' : 'text-muted-foreground'}`}>{text}</span>
}

/**
 * The frame of both figures. The visible "Fixed example" label comes first and is the figure's accessible name, so it is
 * read before the content; the long description, which says in words what the figure draws, is its accessible
 * description (visually hidden, because the figure itself shows the same).
 */
function FigureFrame({ kind, caption, description, children }: { kind: string; caption: ReactNode; description: string; children: ReactNode }) {
  const captionId = useId()
  const descriptionId = useId()
  return (
    <figure className="space-y-3 rounded-md border p-4" data-figure={kind} aria-labelledby={captionId} aria-describedby={descriptionId}>
      <figcaption id={captionId}>{caption}</figcaption>
      <p id={descriptionId} className="sr-only">
        {description}
      </p>
      {children}
    </figure>
  )
}

/** A downward arrow between stages, with a short note. Decorative arrow; the note is real text. */
function StepArrow({ children }: { children: ReactNode }) {
  return (
    <p className="flex items-center justify-center gap-2 text-center">
      <span aria-hidden="true" className="text-2xl text-muted-foreground">
        ↓
      </span>
      <span>{children}</span>
    </p>
  )
}

/**
 * Two sentences with the same token. Stage 1: tokens and the target's ID. Stage 2: the embedding table drawn as a table
 * with numbered rows; both targets read the same row, and the other rows show only their ID. Stage 3: for each
 * sentence, the rows of all its tokens enter layer 1 (an empty box) and new vectors come out; the target enters with
 * the same vector in both sentences and can come out with different ones.
 */
export function TracksFigure() {
  const { t } = useTranslation('tokenEmbeddings')
  const { integer } = useLocaleFormat()
  const example = useExample()
  const stage = 'font-semibold'
  const target = example.position
  const word = example.token.trim()
  const outputLetters = ['a', 'b']

  // The rows drawn: the first ones, the target with its neighbours and the last valid ID; null is a gap (⋮).
  const rows: (number | null)[] = [0, 1, null, example.id - 1, example.id, example.id + 1, null, lastId]

  return (
    <FigureFrame kind="tracks" caption={<strong>{t('figure.label')}</strong>} description={t('figure.tracks.description')}>
      <div className="mx-auto w-fit max-w-full space-y-3">
        <p className={stage}>{t('figure.tracks.stageToken')}</p>
        <div className="grid gap-3 md:grid-cols-2">
          {example.sentences.map((sentence, index) => (
            <div key={sentence} className="space-y-1 rounded-md border bg-slate-50 p-2">
              <p className="font-medium">{t('figure.tracks.sentence', { number: index + 1 })}</p>
              <Chips tokens={example.tokens[index]!} target={target} />
              <p className="text-muted-foreground">{t('figure.tracks.token', { id: String(example.id), position: integer(target) })}</p>
            </div>
          ))}
        </div>

        <StepArrow>{t('figure.tracks.lookup', { id: String(example.id) })}</StepArrow>

        <p className={stage}>{t('figure.tracks.stageTable')}</p>
        <div className="overflow-x-auto">
          <table className="mx-auto border-collapse" data-figure-table="">
            <thead>
              <tr>
                <th scope="col" className="border border-slate-300 bg-slate-100 px-3 py-1 text-left font-medium">
                  {t('figure.tracks.tableId')}
                </th>
                <th scope="col" className="border border-slate-300 bg-slate-100 px-3 py-1 text-left font-medium">
                  {t('figure.tracks.tableNumbers', { count: integer(dimension) })}
                </th>
                <th scope="col" className="px-3 py-1">
                  <span className="sr-only">{t('figure.tracks.tableReadBy')}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((id, index) => {
                const isTarget = id === example.id
                const cell = `border px-3 py-1 ${isTarget ? 'border-2 border-indigo-700 bg-indigo-50' : 'border-slate-300'}`
                return (
                  <tr key={index} data-table-row={id ?? 'gap'} data-target={isTarget ? 'true' : undefined}>
                    <td className={`${cell} font-mono tabular-nums ${isTarget ? 'font-semibold' : ''}`}>{id === null ? '⋮' : String(id)}</td>
                    <td className={cell}>{id === null ? '⋮' : <Vector text={isTarget ? symbolic('x') : '…'} highlight={isTarget} />}</td>
                    <td className="px-3 py-1">
                      {isTarget ? (
                        <span className="flex flex-wrap items-center gap-1 font-medium" data-figure-pointer="">
                          <span aria-hidden="true" className="text-xl text-indigo-700">
                            ←
                          </span>
                          <Chip value={example.token} kind="target" />
                          {t('figure.tracks.pointer')}
                        </span>
                      ) : null}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>

        <StepArrow>{t('figure.tracks.toLayers')}</StepArrow>

        <p className={stage}>{t('figure.tracks.stageLayers')}</p>
        {example.tokens.map((tokens, sentence) => (
          <div key={sentence} className="space-y-2 rounded-md border p-2" data-figure-layers="">
            <p className="font-medium">{t('figure.tracks.sentence', { number: sentence + 1 })}</p>
            <div className="flex flex-col items-center gap-2 md:flex-row md:items-stretch">
              <div className="space-y-1">
                <p className="font-medium">{t('figure.tracks.input')}</p>
                <ul className="space-y-1" data-figure-column="input">
                  {tokens.map((token, index) => (
                    <li key={index} className="flex items-center gap-2">
                      <Chip value={token} kind={index === target ? 'target' : 'plain'} />
                      <Vector text={index === target ? symbolic('x') : unnamed} highlight={index === target} />
                    </li>
                  ))}
                </ul>
              </div>
              <span aria-hidden="true" className="self-center text-2xl text-muted-foreground">
                <span className="hidden md:inline">→</span>
                <span className="md:hidden">↓</span>
              </span>
              <div className="flex flex-col items-center gap-1 self-stretch">
                <p className="font-medium">{t('figure.tracks.layer')}</p>
                {/* Intentionally empty: what happens inside a layer is described in the text, not drawn. */}
                <div className="min-h-16 w-24 flex-1 rounded-md border-2 border-dashed border-slate-400 bg-slate-50" data-figure-layer-box="" />
              </div>
              <span aria-hidden="true" className="self-center text-2xl text-muted-foreground">
                <span className="hidden md:inline">→</span>
                <span className="md:hidden">↓</span>
              </span>
              <div className="space-y-1">
                <p className="font-medium">{t('figure.tracks.output')}</p>
                <ul className="space-y-1" data-figure-column="output">
                  {tokens.map((token, index) => (
                    <li key={index} className="flex items-center gap-2">
                      <Chip value={token} kind={index === target ? 'target' : 'plain'} />
                      <Vector text={index === target ? symbolic(outputLetters[sentence]!) : unnamed} highlight={index === target} />
                    </li>
                  ))}
                </ul>
              </div>
            </div>
          </div>
        ))}
        <p>{t('figure.tracks.repeat')}</p>
        <ul className="list-disc space-y-1 pl-5">
          <li>{t('figure.tracks.inputSame', { token: word })}</li>
          <li>{t('figure.tracks.outputDiffer')}</li>
        </ul>
        <p className="text-muted-foreground">{t('figure.tracks.spaceNote')}</p>
      </div>
    </FigureFrame>
  )
}

// The gradient of the weight boxes: light for a small weight, dark for a large one. A longer fill reaches a darker
// colour, so the colour and the length say the same thing, and the number next to each box says it in text.
const gradient = 'linear-gradient(to right, #e0e7ff, #3730a3)'

/**
 * One sentence with tokens after the target. Each earlier token, and the target itself, gets a box filled with the
 * gradient in proportion to an illustrative weight, the weight as a number and a word (more weight, less weight, the
 * token itself); the later tokens are marked as not used.
 */
export function AttentionFigure() {
  const { t } = useTranslation('tokenEmbeddings')
  const { twoDecimals } = useLocaleFormat()
  const example = useExample()
  const { tokens, highlight, weights } = example.attention
  const target = example.position
  const earlier = tokens.slice(0, target + 1)
  const later = tokens.slice(target + 1)
  const largest = Math.max(...weights)

  return (
    <FigureFrame
      kind="attention"
      caption={
        <>
          <strong>{t('figure.label')}</strong> {t('figure.attention.illustrative')} {t('figure.attention.simplified')}
        </>
      }
      description={t('figure.attention.description')}
    >
      <div className="mx-auto w-fit max-w-full space-y-3">
        <div className="space-y-1">
          <p className="font-medium">{t('figure.attention.sentence')}</p>
          <Chips tokens={tokens} target={target} />
        </div>
        <p className="flex flex-wrap items-center gap-1 font-medium">
          {t('figure.attention.heading')} <Chip value={example.token} kind="target" />
        </p>
        <ul className="space-y-1" data-figure-weights="">
          {earlier.map((token, index) => {
            const kind = index === target ? 'self' : highlight.includes(index) ? 'more' : 'less'
            const weight = weights[index] ?? 0
            const share = largest > 0 ? weight / largest : 0
            return (
              <li key={index} className="grid grid-cols-[5rem_7rem_auto] items-center gap-2" data-weight={kind}>
                <span>
                  <Chip value={token} kind={index === target ? 'target' : 'plain'} />
                </span>
                <span aria-hidden="true" className="block h-5 overflow-hidden rounded-sm border border-slate-400 bg-white">
                  <span
                    className="block h-full"
                    data-weight-fill=""
                    style={{ width: `${share * 100}%`, backgroundImage: gradient, backgroundSize: `${share > 0 ? 100 / share : 100}% 100%` }}
                  />
                </span>
                <span>
                  <span className="font-mono tabular-nums" data-weight-value="">
                    {twoDecimals(weight)}
                  </span>{' '}
                  · {t(`figure.attention.${kind}`)}
                </span>
              </li>
            )
          })}
          <li className="grid grid-cols-[5rem_auto] items-center gap-2" data-weight="later">
            <span className="flex flex-wrap gap-1">
              {later.map((token, index) => (
                <Chip key={index} value={token} kind="later" />
              ))}
            </span>
            <span>{t('figure.attention.later')}</span>
          </li>
        </ul>
        <p className="flex flex-wrap items-center gap-2" data-figure-scale="">
          {t('figure.attention.less')}
          <span aria-hidden="true" className="inline-block h-3 w-24 rounded-sm border border-slate-400" style={{ backgroundImage: gradient }} />
          {t('figure.attention.more')}
        </p>
        <p className="flex flex-wrap items-center gap-1">
          {t('figure.attention.result')} <Chip value={example.token} kind="target" />
        </p>
      </div>
    </FigureFrame>
  )
}
