import 'i18next'
import type enUSChunking from './locales/en-US/chunking.json'
import type enUSCommon from './locales/en-US/common.json'
import type enUSTextEmbeddings from './locales/en-US/textEmbeddings.json'
import type enUSTokenEmbeddings from './locales/en-US/tokenEmbeddings.json'
import type enUSTokenization from './locales/en-US/tokenization.json'
import type enUSHybridSearch from './locales/en-US/hybridSearch.json'
import type enUSLanguageModelInference from './locales/en-US/languageModelInference.json'
import type enUSVectorSearch from './locales/en-US/vectorSearch.json'
import type enUSVectorization from './locales/en-US/vectorization.json'

// Gives compile-time checking of translation keys against the English resources.
declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'common'
    resources: {
      common: typeof enUSCommon
      chunking: typeof enUSChunking
      tokenization: typeof enUSTokenization
      vectorization: typeof enUSVectorization
      textEmbeddings: typeof enUSTextEmbeddings
      vectorSearch: typeof enUSVectorSearch
      hybridSearch: typeof enUSHybridSearch
      tokenEmbeddings: typeof enUSTokenEmbeddings
      languageModelInference: typeof enUSLanguageModelInference
    }
    returnNull: false
  }
}
