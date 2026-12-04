import 'i18next'
import type enUSChunking from './locales/en-US/chunking.json'
import type enUSCommon from './locales/en-US/common.json'
import type enUSTextEmbeddings from './locales/en-US/textEmbeddings.json'
import type enUSTokenization from './locales/en-US/tokenization.json'
import type enUSVectorDatabase from './locales/en-US/vectorDatabase.json'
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
      vectorDatabase: typeof enUSVectorDatabase
    }
    returnNull: false
  }
}
