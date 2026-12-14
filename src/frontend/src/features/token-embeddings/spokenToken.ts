import { useTranslation } from 'react-i18next'

/** What a screen reader says for a token: whitespace is named, because a leading space inside quotes is not announced. */
export function useSpokenToken() {
  const { t } = useTranslation('tokenEmbeddings')
  return (value: string | null) => {
    if (value === null) return t('tokens.partial')
    if (value.trim() === '') return t('tokens.whitespace')
    return `“${value}”`
  }
}
