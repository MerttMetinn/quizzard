import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useBlocker, useNavigate } from 'react-router'
import { ApiError } from '../api/http'
import type { PackDetail, SavePackRequest } from '../api/packs'
import {
  emptyPack,
  emptyQuestion,
  fromDetail,
  fromServerErrors,
  limits,
  snapshot,
  toRequest,
  validate,
  type FormErrors,
  type PackDraft,
  type QuestionDraft,
} from '../packs/packForm'
import { ConfirmDialog } from './ConfirmDialog'
import { Button } from './ui/Button'
import { buttonClass } from './ui/buttonClass'
import { Field } from './ui/Field'
import { CloseIcon, PlusIcon } from './ui/Icon'
import { Stage } from './ui/Stage'

interface PackFormProps {
  /** Düzenlenen paket; yoksa yeni paket oluşturulur. */
  pack?: PackDetail
  onSave: (request: SavePackRequest) => Promise<unknown>
  onDelete?: () => Promise<unknown>
}

export function PackForm({ pack, onSave, onDelete }: PackFormProps) {
  const navigate = useNavigate()
  const [draft, setDraft] = useState<PackDraft>(() => (pack ? fromDetail(pack) : emptyPack()))
  const [savedSnapshot] = useState(() => snapshot(draft))
  const [errors, setErrors] = useState<FormErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [confirmingDelete, setConfirmingDelete] = useState(false)

  const isDirty = snapshot(draft) !== savedSnapshot
  // Kayıt/silme başarılı olunca sayfadan çıkışı engellememek için. Ref: engelleyici fonksiyon
  // navigasyon anında çalışır; state güncellemesi o ana kadar render'a yansımamış olabilir.
  const leavingRef = useRef(false)

  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      isDirty && !leavingRef.current && currentLocation.pathname !== nextLocation.pathname,
  )

  // Sekme kapatma / yenileme: tarayıcının kendi "çıkılsın mı?" penceresi (dış sistemle senkron).
  useEffect(() => {
    if (!isDirty) return
    const warn = (event: BeforeUnloadEvent) => event.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [isDirty])

  function leaveTo(path: string) {
    leavingRef.current = true
    void navigate(path)
  }

  function updateQuestion(index: number, change: Partial<QuestionDraft>) {
    setDraft((d) => ({
      ...d,
      questions: d.questions.map((q, i) => (i === index ? { ...q, ...change } : q)),
    }))
  }

  function updateChoice(questionIndex: number, choiceIndex: number, value: string) {
    const question = draft.questions[questionIndex]
    updateQuestion(questionIndex, {
      choices: question.choices.map((c, i) => (i === choiceIndex ? value : c)),
    })
  }

  function removeChoice(questionIndex: number, choiceIndex: number) {
    const { choices, correctIndex } = draft.questions[questionIndex]
    updateQuestion(questionIndex, {
      choices: choices.filter((_, i) => i !== choiceIndex),
      // Doğru şık silinirse ilk şık doğru olur; öncesinden biri silinirse işaret kaymasın.
      correctIndex: choiceIndex === correctIndex ? 0 : choiceIndex < correctIndex ? correctIndex - 1 : correctIndex,
    })
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const found = validate(draft)
    setErrors(found)
    if (Object.keys(found).length > 0) {
      setFormError('Kaydedilemedi: işaretli alanları düzelt.')
      return
    }

    setBusy(true)
    setFormError(null)
    try {
      await onSave(toRequest(draft))
      leaveTo('/packs')
    } catch (error) {
      if (error instanceof ApiError && error.problem?.errors) {
        setErrors(fromServerErrors(error.problem.errors))
        setFormError('Kaydedilemedi: işaretli alanları düzelt.')
      } else {
        setFormError('Büyü ters tepti! Paket kaydedilemedi, tekrar dene.')
      }
      setBusy(false)
    }
  }

  async function handleDelete() {
    if (!onDelete) return
    setBusy(true)
    try {
      await onDelete()
      leaveTo('/packs')
    } catch {
      setConfirmingDelete(false)
      setFormError('Büyü ters tepti! Paket silinemedi, tekrar dene.')
      setBusy(false)
    }
  }

  return (
    <>
      <form className="pack-form" noValidate onSubmit={(e) => void handleSubmit(e)}>
        <header className="page-header">
          <h1>{pack ? 'Paketi düzenle' : 'Yeni paket'}</h1>
          <p className="muted">İç espriler serbest, kırıcı olmak yasak.</p>
        </header>

        <Stage as="section" thin className="form-section">
          <Field id="pack-title" label="Başlık" error={errors.title}>
            {(props) => (
              <input
                {...props}
                maxLength={limits.titleMax}
                value={draft.title}
                onChange={(e) => setDraft((d) => ({ ...d, title: e.target.value }))}
              />
            )}
          </Field>
          <Field id="pack-description" label="Açıklama (isteğe bağlı)" error={errors.description}>
            {(props) => (
              <textarea
                {...props}
                rows={2}
                maxLength={limits.descriptionMax}
                value={draft.description}
                onChange={(e) => setDraft((d) => ({ ...d, description: e.target.value }))}
              />
            )}
          </Field>
        </Stage>

        {draft.questions.map((question, qi) => (
          <QuestionEditor
            key={question.key}
            index={qi}
            question={question}
            errors={errors}
            canRemove={draft.questions.length > limits.questionsMin}
            onChange={(change) => updateQuestion(qi, change)}
            onChoiceChange={(ci, value) => updateChoice(qi, ci, value)}
            onChoiceRemove={(ci) => removeChoice(qi, ci)}
            onRemove={() => setDraft((d) => ({ ...d, questions: d.questions.filter((_, i) => i !== qi) }))}
          />
        ))}

        {errors.questions && <p className="field-error">{errors.questions}</p>}

        <Button
          variant="ikincil"
          disabled={draft.questions.length >= limits.questionsMax}
          onClick={() => setDraft((d) => ({ ...d, questions: [...d.questions, emptyQuestion()] }))}
        >
          <PlusIcon className="simge" />
          Soru ekle
        </Button>

        {formError && (
          <p className="form-error" role="alert">
            {formError}
          </p>
        )}

        <div className="form-actions">
          {onDelete && (
            <Button
              variant="tehlike"
              className="form-actions__delete"
              onClick={() => setConfirmingDelete(true)}
              disabled={busy}
            >
              Paketi sil
            </Button>
          )}
          <Link to="/packs" className={buttonClass('ikincil')}>
            Vazgeç
          </Link>
          <Button type="submit" disabled={busy}>
            {busy ? 'Kaydediliyor…' : 'Kaydet'}
          </Button>
        </div>
      </form>

      {confirmingDelete && (
        <ConfirmDialog
          title="Paket silinsin mi?"
          message={`"${pack?.title}" ve tüm soruları kalıcı olarak silinecek. Bu işlem geri alınamaz.`}
          confirmLabel="Evet, sil"
          cancelLabel="Vazgeç"
          busy={busy}
          onConfirm={() => void handleDelete()}
          onCancel={() => setConfirmingDelete(false)}
        />
      )}

      {blocker.state === 'blocked' && (
        <ConfirmDialog
          title="Kaydedilmemiş değişiklikler var"
          message="Sayfadan çıkarsan yaptığın değişiklikler kaybolacak."
          confirmLabel="Çık"
          cancelLabel="Düzenlemeye devam et"
          onConfirm={() => blocker.proceed()}
          onCancel={() => blocker.reset()}
        />
      )}
    </>
  )
}

interface QuestionEditorProps {
  index: number
  question: QuestionDraft
  errors: FormErrors
  canRemove: boolean
  onChange: (change: Partial<QuestionDraft>) => void
  onChoiceChange: (choiceIndex: number, value: string) => void
  onChoiceRemove: (choiceIndex: number) => void
  onRemove: () => void
}

function QuestionEditor({
  index,
  question,
  errors,
  canRemove,
  onChange,
  onChoiceChange,
  onChoiceRemove,
  onRemove,
}: QuestionEditorProps) {
  const path = `questions.${index}`
  const id = `q-${question.key}`
  const number = index + 1
  const choicesError = errors[`${path}.choices`] ?? errors[`${path}.correctIndex`]

  return (
    <Stage as="fieldset" thin className="form-section question-editor">
      <legend>Soru {number}</legend>

      <Field id={`${id}-text`} label="Soru metni" error={errors[`${path}.text`]}>
        {(props) => (
          <textarea
            {...props}
            rows={2}
            maxLength={limits.textMax}
            value={question.text}
            onChange={(e) => onChange({ text: e.target.value })}
          />
        )}
      </Field>

      <Field id={`${id}-category`} label="Kategori (isteğe bağlı)" error={errors[`${path}.category`]}>
        {(props) => (
          <input
            {...props}
            maxLength={limits.categoryMax}
            placeholder="Genel"
            value={question.category}
            onChange={(e) => onChange({ category: e.target.value })}
          />
        )}
      </Field>

      <div
        className="choices-editor"
        role="radiogroup"
        aria-label={`Soru ${number} şıkları`}
        aria-describedby={choicesError ? `${id}-choices-error` : undefined}
      >
        <p className="choices-editor__hint">Şıklar — doğru olanı işaretle</p>
        {question.choices.map((choice, ci) => (
          <div className="choice-row" key={ci}>
            <input
              type="radio"
              name={`${id}-correct`}
              aria-label={`Şık ${ci + 1} doğru cevap`}
              checked={question.correctIndex === ci}
              onChange={() => onChange({ correctIndex: ci })}
            />
            <input
              aria-label={`Şık ${ci + 1}`}
              maxLength={limits.choiceMax}
              value={choice}
              aria-invalid={choicesError ? true : undefined}
              onChange={(e) => onChoiceChange(ci, e.target.value)}
            />
            <Button
              variant="simge"
              aria-label={`Şık ${ci + 1}'i sil`}
              disabled={question.choices.length <= limits.choicesMin}
              onClick={() => onChoiceRemove(ci)}
            >
              <CloseIcon className="simge" />
            </Button>
          </div>
        ))}
        {choicesError && (
          <p id={`${id}-choices-error`} className="field-error">
            {choicesError}
          </p>
        )}
      </div>

      <div className="question-editor__actions">
        <Button
          variant="ikincil"
          disabled={question.choices.length >= limits.choicesMax}
          onClick={() => onChange({ choices: [...question.choices, ''] })}
        >
          <PlusIcon className="simge" />
          Şık ekle
        </Button>
        <Button variant="ikincil" disabled={!canRemove} onClick={onRemove}>
          Soruyu sil
        </Button>
      </div>
    </Stage>
  )
}
