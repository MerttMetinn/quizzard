import type { ReactNode } from 'react'

export interface FieldControlProps {
  id: string
  'aria-invalid'?: boolean
  'aria-describedby'?: string
}

interface FieldProps {
  id: string
  label: string
  error?: string
  children: (props: FieldControlProps) => ReactNode
}

/** Etiket + kontrol + hata mesajı; hata, ekran okuyucu için kontrole aria-describedby ile bağlanır. */
export function Field({ id, label, error, children }: FieldProps) {
  const errorId = `${id}-error`
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children({
        id,
        'aria-invalid': error ? true : undefined,
        'aria-describedby': error ? errorId : undefined,
      })}
      {error && (
        <p id={errorId} className="field-error">
          {error}
        </p>
      )}
    </div>
  )
}
