import { useId } from 'react'
import { Button } from './ui/Button'
import { Stage } from './ui/Stage'

interface ConfirmDialogProps {
  title: string
  message: string
  confirmLabel: string
  cancelLabel: string
  onConfirm: () => void
  onCancel: () => void
  busy?: boolean
}

export function ConfirmDialog({
  title,
  message,
  confirmLabel,
  cancelLabel,
  onConfirm,
  onCancel,
  busy = false,
}: ConfirmDialogProps) {
  const titleId = useId()
  const messageId = useId()

  return (
    <div className="dialog-backdrop" onKeyDown={(e) => e.key === 'Escape' && !busy && onCancel()}>
      <Stage className="dialog" thin lightUp role="alertdialog" aria-modal="true" aria-labelledby={titleId} aria-describedby={messageId}>
        <h2 id={titleId}>{title}</h2>
        <p id={messageId}>{message}</p>
        <div className="dialog__actions">
          {/* Güvenli seçenek odakta başlar: yanlışlıkla Enter'a basmak bir şey silmesin. */}
          <Button variant="ikincil" onClick={onCancel} disabled={busy} autoFocus>
            {cancelLabel}
          </Button>
          <Button variant="birincil" onClick={onConfirm} disabled={busy}>
            {confirmLabel}
          </Button>
        </div>
      </Stage>
    </div>
  )
}
