/**
 * One editable document. The ID belongs to the text box: it is only used for React keys and for the focus.
 * It is never sent to the API or used to compare runs.
 */
export interface DocumentField {
  id: number
  text: string
}

let nextId = 0

export const newField = (text: string): DocumentField => ({ id: nextId++, text })

export const toFields = (documents: readonly string[]): DocumentField[] => documents.map(newField)
