import i18next, { type i18n } from 'i18next'
import LanguageDetector from 'i18next-browser-languagedetector'
import { initReactI18next } from 'react-i18next'
import enUSChunking from './locales/en-US/chunking.json'
import enUSCommon from './locales/en-US/common.json'
import enUSTextEmbeddings from './locales/en-US/textEmbeddings.json'
import enUSTokenEmbeddings from './locales/en-US/tokenEmbeddings.json'
import enUSTokenization from './locales/en-US/tokenization.json'
import enUSHybridSearch from './locales/en-US/hybridSearch.json'
import enUSLanguageModelInference from './locales/en-US/languageModelInference.json'
import enUSVectorSearch from './locales/en-US/vectorSearch.json'
import enUSVectorization from './locales/en-US/vectorization.json'
import ptBRChunking from './locales/pt-BR/chunking.json'
import ptBRCommon from './locales/pt-BR/common.json'
import ptBRTextEmbeddings from './locales/pt-BR/textEmbeddings.json'
import ptBRTokenEmbeddings from './locales/pt-BR/tokenEmbeddings.json'
import ptBRTokenization from './locales/pt-BR/tokenization.json'
import ptBRHybridSearch from './locales/pt-BR/hybridSearch.json'
import ptBRLanguageModelInference from './locales/pt-BR/languageModelInference.json'
import ptBRVectorSearch from './locales/pt-BR/vectorSearch.json'
import ptBRVectorization from './locales/pt-BR/vectorization.json'
import {
  fallbackLanguage,
  languageStorageKey,
  matchSupportedLanguage,
  supportedLanguages,
  type SupportedLanguage,
} from './languages'

export const defaultNamespace = 'common'

// One namespace per lab, plus "common" for the application shell.
export const resources = {
  'en-US': {
    common: enUSCommon,
    chunking: enUSChunking,
    tokenization: enUSTokenization,
    vectorization: enUSVectorization,
    textEmbeddings: enUSTextEmbeddings,
    vectorSearch: enUSVectorSearch,
    hybridSearch: enUSHybridSearch,
    tokenEmbeddings: enUSTokenEmbeddings,
    languageModelInference: enUSLanguageModelInference,
  },
  'pt-BR': {
    common: ptBRCommon,
    chunking: ptBRChunking,
    tokenization: ptBRTokenization,
    vectorization: ptBRVectorization,
    textEmbeddings: ptBRTextEmbeddings,
    vectorSearch: ptBRVectorSearch,
    hybridSearch: ptBRHybridSearch,
    tokenEmbeddings: ptBRTokenEmbeddings,
    languageModelInference: ptBRLanguageModelInference,
  },
} as const

/**
 * Creates an independent i18next instance. The app uses one shared instance;
 * tests create fresh ones so detection can be checked from a clean state.
 *
 * Detection order: explicit choice saved in localStorage, then the browser language.
 * Detected languages are not written back to storage; only an explicit choice is saved.
 */
export function createAppI18n(): i18n {
  const instance = i18next.createInstance()

  instance.on('languageChanged', (language) => {
    if (typeof document !== 'undefined') {
      document.documentElement.lang = language
    }
  })

  void instance
    .use(LanguageDetector)
    .use(initReactI18next)
    .init({
      resources,
      defaultNS: defaultNamespace,
      ns: Object.keys(resources['en-US']),
      supportedLngs: [...supportedLanguages],
      fallbackLng: fallbackLanguage,
      load: 'currentOnly',
      initAsync: false,
      interpolation: { escapeValue: false }, // React already escapes output.
      returnNull: false,
      detection: {
        order: ['localStorage', 'navigator'],
        lookupLocalStorage: languageStorageKey,
        caches: [],
        // Unsupported candidates are left unchanged so i18next skips them and tries the next
        // one (e.g. an invalid stored value falls through to the browser language), then en-US.
        convertDetectedLanguage: (tag) => matchSupportedLanguage(tag) ?? tag,
      },
    })

  return instance
}

/** Changes the language and remembers it as the learner's explicit choice. */
export async function changeAppLanguage(instance: i18n, language: SupportedLanguage): Promise<void> {
  try {
    window.localStorage.setItem(languageStorageKey, language)
  } catch {
    // Storage can be unavailable (private mode, blocked storage). The switch still works for this visit.
  }
  await instance.changeLanguage(language)
}

export const appI18n = createAppI18n()
