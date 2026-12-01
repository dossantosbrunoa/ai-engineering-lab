import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { X } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { Button } from '@/components/ui/button'
import { useErrorMessage, useLocaleFormat } from '../format'
import { newField, toFields, type DocumentField } from '../documentFields'
import { findSample, samples } from '../samples'
import { limits, type ApiError } from '../types'

// aria-disabled instead of disabled: a disabled button loses the keyboard focus. The click does nothing.
const ariaDisabledClass = 'text-base aria-disabled:cursor-not-allowed aria-disabled:opacity-50'

interface DocumentFieldsProps {
  fields: readonly DocumentField[]
  onChange: (fields: DocumentField[]) => void
  onClear: () => void
  /** Errors about one document, by its current position. */
  documentErrors: ReadonlyMap<number, ApiError[]>
  /** Errors about the list of documents. */
  listErrors: readonly ApiError[]
  /** The Run button, shown after Add document and Clear. */
  children: ReactNode
}

/**
 * The editable corpus. Nothing here calls the API. Each text box keeps its own ID, so React never moves the
 * focus or the cursor to another document when one is added or removed.
 *
 * It renders two cells of the experiment grid: the documents, and the buttons below them. They are separate
 * because the loading and error states are below both columns.
 */
export function DocumentFields({ fields, onChange, onClear, documentErrors, listErrors, children }: DocumentFieldsProps) {
  const { t } = useTranslation('vectorization')
  const { integer } = useLocaleFormat()
  const errorMessage = useErrorMessage()
  const id = useId()
  const textareas = useRef(new Map<number, HTMLTextAreaElement>())
  // The text box that receives the focus once the change is on the page.
  const focusNext = useRef<number | null>(null)
  // Stored as data, so the announcement follows the language.
  const [announcement, setAnnouncement] = useState<{ key: 'added' | 'removed'; number: number; total: number } | null>(null)

  useEffect(() => {
    if (focusNext.current === null) return
    textareas.current.get(focusNext.current)?.focus()
    focusNext.current = null
  }, [fields])

  const canAdd = fields.length < limits.maxDocuments
  const canRemove = fields.length > limits.minDocuments
  const loadedSample = findSample(fields.map((field) => field.text))

  function add() {
    if (!canAdd) return
    const field = newField('')
    focusNext.current = field.id
    setAnnouncement({ key: 'added', number: fields.length + 1, total: fields.length + 1 })
    onChange([...fields, field])
  }

  function remove(index: number) {
    if (!canRemove) return
    const remaining = fields.filter((_, position) => position !== index)
    // The document that takes the removed position, or the last one when there is none after it.
    focusNext.current = remaining[Math.min(index, remaining.length - 1)]!.id
    setAnnouncement({ key: 'removed', number: index + 1, total: remaining.length })
    onChange(remaining)
  }

  return (
    <>
      <div
        role="group"
        aria-label={t('input.heading')}
        className="min-w-0 space-y-3"
        data-experiment-cell="documents"
      >
        {/* Sample buttons are actions that fill the text boxes, not tabs; they never call the API. */}
        <div role="group" aria-labelledby={`${id}-samples`} className="flex flex-wrap items-center gap-2">
          <span id={`${id}-samples`} className="font-medium">
            {t('input.samples')}:
          </span>
          {samples.map((sample) => (
            <Button
              key={sample.id}
              type="button"
              variant="outline"
              size="sm"
              className="text-base"
              aria-pressed={loadedSample?.id === sample.id}
              onClick={() => {
                setAnnouncement(null)
                onChange(toFields(sample.documents))
              }}
            >
              {t(`samples.${sample.id}`)}
            </Button>
          ))}
        </div>
        {loadedSample ? (
          <p className="break-words text-muted-foreground" data-testid="sample-info">
            {t('input.sampleInfo', { path: loadedSample.path })}
          </p>
        ) : null}

        {/* Its fixed height (254px) fits exactly three documents; with more, it scrolls. The space for the scroll bar
            is always reserved, so the text boxes do not change width. */}
        <ol
          className="h-63.5 scroll-py-3 space-y-3 overflow-y-auto rounded-md border p-3 [scrollbar-gutter:stable]"
          data-document-list=""
        >
          {fields.map((field, index) => {
            const number = integer(index + 1)
            const errors = documentErrors.get(index) ?? []
            const fieldId = `${id}-document-${field.id}`
            return (
              <li key={field.id} className="space-y-1" data-document-index={index}>
                <div className="flex items-center gap-2">
                  <label htmlFor={fieldId} className="font-medium">
                    {t('input.documentLabel', { number })}
                  </label>
                  {/* No aria-live: the length is part of the text box's description, so it is not announced on every key press. */}
                  <p id={`${fieldId}-length`} className="ml-auto text-muted-foreground tabular-nums">
                    <span aria-hidden="true">
                      {integer(field.text.length)}/{integer(limits.maxDocumentLength)}
                    </span>
                    <span className="sr-only">
                      {t('input.length', { value: integer(field.text.length), max: integer(limits.maxDocumentLength) })}
                    </span>
                  </p>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className={`size-7 text-muted-foreground ${ariaDisabledClass}`}
                    aria-label={t('input.removeLabel', { number })}
                    aria-disabled={!canRemove}
                    onClick={() => remove(index)}
                  >
                    <X aria-hidden="true" />
                  </Button>
                </div>
                {/* No maxLength, so a long paste is never cut silently. The box is as tall as one line of text, and
                    longer text scrolls sideways. It is a textarea and not an input, because an input would remove
                    line breaks. */}
                <textarea
                  id={fieldId}
                  ref={(element) => {
                    if (element === null) textareas.current.delete(field.id)
                    else textareas.current.set(field.id, element)
                  }}
                  value={field.text}
                  spellCheck={false}
                  onChange={(event) =>
                    onChange(fields.map((other) => (other.id === field.id ? { ...other, text: event.target.value } : other)))
                  }
                  // Shows the whole document: its number, text box and errors. The browser only makes sure that the
                  // text box is visible, so the number above it could stay hidden.
                  onFocus={(event) => event.currentTarget.closest('li')?.scrollIntoView({ block: 'nearest' })}
                  aria-invalid={errors.length > 0}
                  aria-describedby={errors.length > 0 ? `${fieldId}-length ${fieldId}-error` : `${fieldId}-length`}
                  className="block h-9 w-full resize-none overflow-x-auto overflow-y-hidden rounded-md border border-input bg-background px-2 py-1 font-mono whitespace-pre [scrollbar-width:none] focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none aria-invalid:border-destructive"
                />
                {errors.length > 0 ? (
                  <p id={`${fieldId}-error`} className="text-destructive">
                    {errors.map(errorMessage).join(' ')}
                  </p>
                ) : null}
              </li>
            )
          })}
        </ol>
      </div>

      {/* gap and not space-y: space-y would add a margin between the buttons and the invisible announcement, and
          the result must end exactly where the buttons end. */}
      <div className="flex min-w-0 flex-col gap-3" data-experiment-cell="actions">
        {listErrors.length > 0 ? (
          <p className="text-destructive" data-testid="documents-error">
            {listErrors.map(errorMessage).join(' ')}
          </p>
        ) : null}

        <div className="flex flex-wrap gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            className={ariaDisabledClass}
            aria-label={t('input.addLabel')}
            aria-disabled={!canAdd}
            onClick={add}
          >
            {t('input.add')}
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="text-base"
            onClick={() => {
              setAnnouncement(null)
              onClear()
            }}
          >
            {t('input.clear')}
          </Button>
          {children}
        </div>

        <p role="status" className="sr-only" data-testid="document-announcement">
          {announcement
            ? t(`input.${announcement.key}`, { number: integer(announcement.number), total: integer(announcement.total) })
            : null}
        </p>
      </div>
    </>
  )
}
