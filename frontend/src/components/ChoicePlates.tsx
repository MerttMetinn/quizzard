import type { ReactNode } from 'react'

export type PlateState = 'idle' | 'selected' | 'correct' | 'wrong' | 'dimmed'

interface ChoicePlatesProps {
  choices: string[]
  stateOf?: (index: number) => PlateState
  disabled?: boolean
  onSelect?: (index: number) => void
  className?: string
  label?: string
  /** Şıkkın sağına eklenen bilgi (ör. cevap gösteriminde kaç kişinin seçtiği). */
  detailOf?: (index: number) => ReactNode
}

const letters = ['A', 'B', 'C', 'D', 'E', 'F']

const stateClass: Record<PlateState, string> = {
  idle: '',
  selected: 'tasvir--secili',
  correct: 'tasvir--dogru',
  wrong: 'tasvir--yanlis',
  dimmed: 'tasvir--soluk',
}

/**
 * Cevap şıkları: perdeye bastırılan deri tasvirler. Harfli "göz", TV'deki şıkla
 * telefondaki butonu birbirine bağlar; renk tek başına anlam taşımaz.
 */
export function ChoicePlates({ choices, stateOf, disabled, onSelect, className, label, detailOf }: ChoicePlatesProps) {
  return (
    <ul className={['tasvirler', className].filter(Boolean).join(' ')} aria-label={label}>
      {choices.map((choice, index) => {
        const state = stateOf?.(index) ?? 'idle'
        return (
          // Şıkların sırası soru boyunca sabit; metin tekrar edebileceği için key olarak index kullanılıyor.
          <li key={index}>
            <button
              type="button"
              className={['tasvir', stateClass[state]].filter(Boolean).join(' ')}
              disabled={disabled}
              onClick={() => onSelect?.(index)}
            >
              <span className="tasvir__goz" aria-hidden="true">
                {letters[index]}
              </span>
              <span>{choice}</span>
              {detailOf && <span className="tasvir__ek">{detailOf(index)}</span>}
            </button>
          </li>
        )
      })}
    </ul>
  )
}
