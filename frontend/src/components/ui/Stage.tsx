import type { ComponentPropsWithoutRef, ElementType } from 'react'

type StageProps<T extends ElementType> = {
  as?: T
  /** İlk göründüğünde perde bir kez yanar (azaltılmış harekette kapalı). */
  lightUp?: boolean
  thin?: boolean
} & ComponentPropsWithoutRef<T>

/** Perde: ışıklı sahne yüzeyi. Sistemin kart bileşeni; soru, form ve diyaloglar bunun üstünde durur. */
export function Stage<T extends ElementType = 'div'>({ as, lightUp, thin, className, ...props }: StageProps<T>) {
  const Tag: ElementType = as ?? 'div'
  const classes = ['perde', thin && 'perde--ince', lightUp && 'perde--yanar', className].filter(Boolean).join(' ')
  return <Tag className={classes} {...props} />
}
