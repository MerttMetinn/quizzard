import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { useLocation, useNavigate, useParams } from 'react-router'
import { ApiError } from '../api/http'
import { joinRoom, nicknameMaxLength, roomCodeLength } from '../api/rooms'
import { Button } from '../components/ui/Button'
import { Field } from '../components/ui/Field'
import { Stage } from '../components/ui/Stage'
import { saveSession } from '../realtime/roomSession'

interface JoinErrors {
  code?: string
  nickname?: string
  general?: string
}

/** Kod + takma adla, hesapsız katılma. QR linkinden gelince kod hazır dolu gelir. */
export function JoinPage() {
  const params = useParams()
  const location = useLocation()
  const navigate = useNavigate()
  const notice = (location.state as { notice?: string } | null)?.notice
  const [code, setCode] = useState((params.code ?? '').toUpperCase())
  const [nickname, setNickname] = useState('')
  const [errors, setErrors] = useState<JoinErrors>({})

  const join = useMutation({
    mutationFn: () => joinRoom(code.trim(), nickname.trim()),
    onSuccess: (player) => {
      saveSession({
        role: 'player',
        code: player.roomCode,
        token: player.playerToken,
        playerId: player.playerId,
        nickname: player.nickname,
      })
      void navigate(`/oda/${player.roomCode}`)
    },
    onError: (error) => setErrors(toErrors(error)),
  })

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const local: JoinErrors = {}
    if (code.trim().length !== roomCodeLength) local.code = `Oda kodu ${roomCodeLength} karakter.`
    if (nickname.trim().length < 2) local.nickname = 'Takma ad 2-16 karakter olmalı.'
    setErrors(local)
    if (!local.code && !local.nickname) join.mutate()
  }

  return (
    <section className="katil">
      <h1>Odaya katıl</h1>
      <p className="katil__aciklama">Büyük ekrandaki kodu yaz, bir takma ad seç. Hesap gerekmez.</p>
      {notice && (
        <p className="katil__uyari" role="status">
          {notice}
        </p>
      )}
      <Stage as="form" lightUp className="katil__form" onSubmit={handleSubmit} noValidate>
        <Field id="oda-kodu" label="Oda kodu" error={errors.code}>
          {(props) => (
            <input
              {...props}
              className="katil__kod"
              value={code}
              onChange={(e) => setCode(e.target.value.toUpperCase())}
              maxLength={roomCodeLength}
              autoCapitalize="characters"
              autoComplete="off"
              spellCheck={false}
            />
          )}
        </Field>
        <Field id="takma-ad" label="Takma ad" error={errors.nickname}>
          {(props) => (
            <input
              {...props}
              value={nickname}
              onChange={(e) => setNickname(e.target.value)}
              maxLength={nicknameMaxLength}
              autoComplete="nickname"
              autoFocus={code.length === roomCodeLength}
            />
          )}
        </Field>
        {errors.general && (
          <p className="field-error" role="alert">
            {errors.general}
          </p>
        )}
        <Button type="submit" variant="birincil" className="btn--genis" disabled={join.isPending}>
          {join.isPending ? 'Katılıyor…' : 'Katıl'}
        </Button>
      </Stage>
    </section>
  )
}

/** Sunucunun Türkçe hata mesajını doğru alana yerleştirir. */
function toErrors(error: unknown): JoinErrors {
  if (!(error instanceof ApiError) || !error.problem) {
    return { general: 'Katılınamadı. Bağlantını kontrol edip tekrar dene.' }
  }
  const { status, title, detail, errors } = error.problem
  if (errors?.Nickname) return { nickname: errors.Nickname[0] }
  if (status === 409 && title === 'Takma ad alınmış.') return { nickname: 'Bu odada bu takma ad alınmış.' }
  if (status === 404) return { code: 'Bu kodla açık bir oda yok.' }
  return { general: [title, detail].filter(Boolean).join(' ') }
}
