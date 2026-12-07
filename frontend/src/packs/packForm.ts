import type { PackDetail, SavePackRequest } from '../api/packs'

// Sınırlar backend ile aynı (Quizzard.Api/Packs/PackContracts.cs, QuestionPackConfiguration, QuestionConfiguration).
export const limits = {
  titleMax: 80,
  descriptionMax: 300,
  questionsMin: 1,
  questionsMax: 200,
  categoryMax: 50,
  textMax: 500,
  choicesMin: 2,
  choicesMax: 6,
  choiceMax: 200,
} as const

export interface QuestionDraft {
  /** Yalnızca React listesinin anahtarı; backend'e gitmez. */
  key: string
  category: string
  text: string
  choices: string[]
  correctIndex: number
}

export interface PackDraft {
  title: string
  description: string
  questions: QuestionDraft[]
}

/**
 * Alan yolu → hata mesajı. Yollar backend'inkilerle aynı biçime indirgenir:
 * "title", "questions", "questions.0.text", "questions.0.choices" …
 */
export type FormErrors = Record<string, string>

let nextKey = 0
const newKey = () => `q${++nextKey}`

export function emptyQuestion(): QuestionDraft {
  return { key: newKey(), category: '', text: '', choices: ['', ''], correctIndex: 0 }
}

export function emptyPack(): PackDraft {
  return { title: '', description: '', questions: [emptyQuestion()] }
}

export function fromDetail(pack: PackDetail): PackDraft {
  return {
    title: pack.title,
    description: pack.description ?? '',
    questions: pack.questions.map((q) => ({
      key: newKey(),
      category: q.category,
      text: q.text,
      choices: [...q.choices],
      correctIndex: q.correctIndex,
    })),
  }
}

export function toRequest(draft: PackDraft): SavePackRequest {
  return {
    title: draft.title.trim(),
    description: draft.description.trim() || null,
    questions: draft.questions.map((q) => ({
      category: q.category.trim() || null,
      text: q.text.trim(),
      choices: q.choices.map((c) => c.trim()),
      correctIndex: q.correctIndex,
    })),
  }
}

/** Değişiklik karşılaştırması için: liste anahtarları ve baştaki/sondaki boşluklar önemsiz. */
export function snapshot(draft: PackDraft): string {
  return JSON.stringify(toRequest(draft))
}

/** Backend'in uyguladığı kuralların aynısı; kullanıcı sunucuya gitmeden hatayı görsün diye. */
export function validate(draft: PackDraft): FormErrors {
  const errors: FormErrors = {}
  const title = draft.title.trim()

  if (title.length === 0) errors.title = 'Başlık zorunlu.'
  else if (title.length > limits.titleMax) errors.title = `Başlık 1-${limits.titleMax} karakter olmalı.`

  if (draft.description.trim().length > limits.descriptionMax) {
    errors.description = `Açıklama en fazla ${limits.descriptionMax} karakter olabilir.`
  }

  const count = draft.questions.length
  if (count < limits.questionsMin || count > limits.questionsMax) {
    errors.questions = `Pakette ${limits.questionsMin}-${limits.questionsMax} soru olmalı.`
  }

  draft.questions.forEach((q, i) => {
    const path = `questions.${i}`
    const text = q.text.trim()
    const choices = q.choices.map((c) => c.trim())

    if (q.category.trim().length > limits.categoryMax) {
      errors[`${path}.category`] = `Kategori en fazla ${limits.categoryMax} karakter olabilir.`
    }

    if (text.length === 0) errors[`${path}.text`] = 'Soru metni zorunlu.'
    else if (text.length > limits.textMax) errors[`${path}.text`] = `Soru metni 1-${limits.textMax} karakter olmalı.`

    if (choices.length < limits.choicesMin || choices.length > limits.choicesMax) {
      errors[`${path}.choices`] = `Her soruda ${limits.choicesMin}-${limits.choicesMax} şık olmalı.`
    } else if (choices.some((c) => c.length === 0 || c.length > limits.choiceMax)) {
      errors[`${path}.choices`] = `Şıklar boş olamaz ve en fazla ${limits.choiceMax} karakter olabilir.`
    } else if (new Set(choices.map((c) => c.toLowerCase())).size !== choices.length) {
      // Backend OrdinalIgnoreCase karşılaştırıyor; yerel ayarsız toLowerCase ona en yakın davranış.
      errors[`${path}.choices`] = 'Aynı şık iki kez yazılamaz.'
    }

    if (q.correctIndex < 0 || q.correctIndex >= choices.length) {
      errors[`${path}.correctIndex`] = 'Doğru cevap şıklardan biri olmalı.'
    }
  })

  return errors
}

/**
 * Backend'in ProblemDetails.errors anahtarlarını ("Questions[0].Text", "questions[0].choices") formdaki
 * yol biçimine ("questions.0.text") çevirir. Her alan için ilk mesaj gösterilir.
 */
export function fromServerErrors(errors: Record<string, string[]>): FormErrors {
  const result: FormErrors = {}
  for (const [key, messages] of Object.entries(errors)) {
    const path = key
      .replace(/\[(\d+)\]/g, '.$1')
      .split('.')
      .map((segment) => segment.charAt(0).toLowerCase() + segment.slice(1))
      .join('.')
    if (messages.length > 0 && !(path in result)) result[path] = messages[0]
  }
  return result
}
