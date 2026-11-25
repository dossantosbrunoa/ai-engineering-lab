import 'i18next'
import type enUSCommon from './locales/en-US/common.json'

// Gives compile-time checking of translation keys against the English resources.
declare module 'i18next' {
  interface CustomTypeOptions {
    defaultNS: 'common'
    resources: {
      common: typeof enUSCommon
    }
    returnNull: false
  }
}
