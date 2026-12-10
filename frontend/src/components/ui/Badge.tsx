import type { ReactNode } from 'react'

interface BadgeProps {
  children: ReactNode
  /** perde: ışıklı perde üstünde (varsayılan), oda: koyu zeminde. */
  tone?: 'perde' | 'oda'
}

export function Badge({ children, tone = 'perde' }: BadgeProps) {
  return <span className={tone === 'oda' ? 'rozet rozet--oda' : 'rozet'}>{children}</span>
}
