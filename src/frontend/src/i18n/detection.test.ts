import { describe, expect, it, vi } from 'vitest'
import { stubBrowserLanguages } from '@/test/render'
import { changeAppLanguage, createAppI18n } from './index'
import { languageStorageKey } from './languages'

describe('language detection', () => {
  it.each([
    [['pt-BR'], 'pt-BR'],
    [['pt-PT', 'en-US'], 'pt-BR'],
    [['en-GB'], 'en-US'],
    [['en-US'], 'en-US'],
    [['fr-FR'], 'en-US'],
    [['ja-JP', 'de-DE'], 'en-US'],
  ])('browser languages %j resolve to %s', (browserLanguages, expected) => {
    stubBrowserLanguages(...browserLanguages)

    const i18n = createAppI18n()

    expect(i18n.language).toBe(expected)
    expect(document.documentElement.lang).toBe(expected)
  })

  it('an explicit choice saved in localStorage wins over the browser language', () => {
    stubBrowserLanguages('en-US')
    window.localStorage.setItem(languageStorageKey, 'pt-BR')

    expect(createAppI18n().language).toBe('pt-BR')
  })

  it('ignores an invalid stored value and uses the browser language', () => {
    stubBrowserLanguages('pt-BR')
    window.localStorage.setItem(languageStorageKey, 'klingon')

    expect(createAppI18n().language).toBe('pt-BR')
  })

  it('does not save the automatically detected language', () => {
    stubBrowserLanguages('pt-BR')

    createAppI18n()

    expect(window.localStorage.getItem(languageStorageKey)).toBeNull()
  })

  it('saves an explicit change, updates <html lang> and is restored on the next visit', async () => {
    stubBrowserLanguages('en-US')
    const first = createAppI18n()

    await changeAppLanguage(first, 'pt-BR')

    expect(window.localStorage.getItem(languageStorageKey)).toBe('pt-BR')
    expect(document.documentElement.lang).toBe('pt-BR')
    expect(first.t('nav.home')).toBe('Início')

    const nextVisit = createAppI18n()
    expect(nextVisit.language).toBe('pt-BR')
  })

  it('still switches language when localStorage is unavailable', async () => {
    stubBrowserLanguages('en-US')
    const i18n = createAppI18n()
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new Error('blocked')
    })

    await changeAppLanguage(i18n, 'pt-BR')

    expect(i18n.language).toBe('pt-BR')
  })

  it('falls back to English text for a key missing in the current language', () => {
    stubBrowserLanguages('pt-BR')
    const i18n = createAppI18n()
    i18n.addResource('en-US', 'common', 'test.onlyInEnglish', 'English only')

    expect(i18n.t('test.onlyInEnglish' as 'nav.home')).toBe('English only')
  })
})
