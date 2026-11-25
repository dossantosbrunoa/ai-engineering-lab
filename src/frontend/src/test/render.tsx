import { render } from '@testing-library/react'
import type { ReactElement } from 'react'
import { I18nextProvider } from 'react-i18next'
import { MemoryRouter } from 'react-router'
import { vi } from 'vitest'
import { createAppI18n } from '@/i18n'

/** Sets the language the fake browser reports, as navigator.languages and navigator.language. */
export function stubBrowserLanguages(...languages: string[]) {
  vi.spyOn(window.navigator, 'languages', 'get').mockReturnValue(languages)
  vi.spyOn(window.navigator, 'language', 'get').mockReturnValue(languages[0] ?? '')
}

/** Renders with a fresh i18n instance so each test starts from a clean detection state. */
export function renderWithProviders(ui: ReactElement, { route = '/' }: { route?: string } = {}) {
  const i18n = createAppI18n()
  const result = render(
    <I18nextProvider i18n={i18n}>
      <MemoryRouter initialEntries={[route]}>{ui}</MemoryRouter>
    </I18nextProvider>,
  )
  return { ...result, i18n }
}
