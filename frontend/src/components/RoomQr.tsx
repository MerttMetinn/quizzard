import { useMemo } from 'react'
import { encode } from 'uqr'

interface RoomQrProps {
  /** QR'ın açacağı adres (katılma linki). */
  value: string
  label: string
  className?: string
}

/**
 * Katılma linkinin QR kodu. Kütüphane yalnızca kodlamayı yapar (hangi kare dolu); çizim bizim SVG'miz,
 * böylece renkler tasarım sisteminden gelir ve HTML enjekte etmeye gerek kalmaz.
 */
export function RoomQr({ value, label, className }: RoomQrProps) {
  const path = useMemo(() => {
    const { data, size } = encode(value, { ecc: 'M', border: 0 })
    let d = ''
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        if (data[y][x]) d += `M${x} ${y}h1v1h-1z`
      }
    }
    return { d, size }
  }, [value])

  return (
    <svg
      className={className}
      viewBox={`-2 -2 ${path.size + 4} ${path.size + 4}`}
      role="img"
      aria-label={label}
      shapeRendering="crispEdges"
    >
      <rect x={-2} y={-2} width={path.size + 4} height={path.size + 4} className="qr__zemin" />
      <path d={path.d} className="qr__kareler" />
    </svg>
  )
}
