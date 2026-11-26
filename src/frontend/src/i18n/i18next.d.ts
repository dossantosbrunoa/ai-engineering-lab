import 'i18next'
import type enUSChunking from './locales/en-US/chunking.json'
import type enUSCommon from './locales/en-US/common.json'

// Gives compile-time checking of translation keys against the English resources.
declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'common'
    resources: {
      common: typeof enUSCommon
      chunking: typeof enUSChunking
    }
    returnNull: false
  }
}
