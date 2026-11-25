import { useId } from 'react'
import { useTranslation } from 'react-i18next'
import { changeAppLanguage } from '@/i18n'
import { isSupportedLanguage, normalizeLanguage, supportedLanguages } from '@/i18n/languages'

/**
 * Visible language selector. A native <select> is used on purpose: it is keyboard
 * and screen-reader accessible without extra code.
 */
export function LanguageSelector() {
  const { t, i18n } = useTranslation()
  const selectId = useId()
  const current = normalizeLanguage(i18n.resolvedLanguage ?? i18n.language)

  return (
    <div className="flex items-center gap-2 text-sm">
      <label htmlFor={selectId} className="font-medium">
        {t('language.label')}
      </label>
      <select
        id={selectId}
        value={current}
        onChange={(event) => {
          const value = event.target.value
          if (isSupportedLanguage(value)) void changeAppLanguage(i18n, value)
        }}
        className="h-9 rounded-md border border-input bg-background px-2 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        {supportedLanguages.map((language) => (
          <option key={language} value={language} lang={language}>
            {t(`language.options.${language}`)}
          </option>
        ))}
      </select>
    </div>
  )
}
