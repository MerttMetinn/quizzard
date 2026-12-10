import type { SVGProps } from 'react'

type IconProps = SVGProps<SVGSVGElement>

const base = {
  viewBox: '0 0 24 24',
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 2,
  strokeLinecap: 'round',
  strokeLinejoin: 'round',
  'aria-hidden': true,
  focusable: false,
} as const

/** Marka işareti: sopasıyla bir tasvir, kemerli başı ve delinmiş gözü. */
export function MarkIcon(props: IconProps) {
  return (
    <svg {...base} viewBox="0 0 32 32" strokeWidth={0} {...props}>
      <path
        fill="currentColor"
        fillRule="evenodd"
        d="M16 2c5.5 0 9 3.8 9 9v8.5c0 1.4-1.1 2.5-2.5 2.5h-13A2.5 2.5 0 0 1 7 19.5V11c0-5.2 3.5-9 9-9Zm0 6.5a3 3 0 1 0 0 6 3 3 0 0 0 0-6Z"
      />
      <rect x="15" y="22" width="2" height="9" rx="1" fill="currentColor" />
    </svg>
  )
}

export function CloseIcon(props: IconProps) {
  return (
    <svg {...base} {...props}>
      <path d="M6 6l12 12M18 6 6 18" />
    </svg>
  )
}

export function PlusIcon(props: IconProps) {
  return (
    <svg {...base} {...props}>
      <path d="M12 5v14M5 12h14" />
    </svg>
  )
}

/** Seri: kandil alevi. */
export function FlameIcon(props: IconProps) {
  return (
    <svg {...base} {...props}>
      <path d="M12 3c1 3.5 5 5.5 5 10a5 5 0 0 1-10 0c0-2.5 1.5-3.5 2-5.5 1 1 1.5 2 1.5 3 1.5-1.5 1.5-4.5 1.5-7.5Z" />
    </svg>
  )
}

/** Boş perde: henüz tasvir yok. */
export function EmptyStageIcon(props: IconProps) {
  return (
    <svg {...base} viewBox="0 0 48 48" strokeWidth={2.5} {...props}>
      <rect x="5" y="7" width="38" height="28" rx="2" />
      <path d="M14 41h20M24 35v6" />
      <path d="M18 21h12" strokeDasharray="3 4" />
    </svg>
  )
}

/** Ses açık: def (tef) ve yayılan ses halkası. */
export function SoundOnIcon(props: IconProps) {
  return (
    <svg {...base} {...props}>
      <path d="M4 9h3l5-4v14l-5-4H4z" />
      <path d="M16 9.5a3.5 3.5 0 0 1 0 5M18.5 7a7 7 0 0 1 0 10" />
    </svg>
  )
}

export function SoundOffIcon(props: IconProps) {
  return (
    <svg {...base} {...props}>
      <path d="M4 9h3l5-4v14l-5-4H4z" />
      <path d="M16 9.5l5 5M21 9.5l-5 5" />
    </svg>
  )
}
