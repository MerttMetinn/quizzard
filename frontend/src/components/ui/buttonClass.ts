export type ButtonVariant = 'birincil' | 'ikincil' | 'tehlike' | 'simge'

/** Buton görünümü; Link gibi buton olmayan öğelerde de aynı sınıflar kullanılır. */
export function buttonClass(variant: ButtonVariant = 'birincil', extra?: string) {
  return ['btn', `btn--${variant}`, extra].filter(Boolean).join(' ')
}
