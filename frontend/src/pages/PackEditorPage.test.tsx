import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { PackDetail } from '../api/packs'
import { jsonResponse, renderApp } from '../test/render'

const existing: PackDetail = {
  id: 'p-1',
  title: 'Doksanlar',
  description: 'Tarkan’dan tamagotchiye',
  createdAt: '2026-12-07T10:00:00Z',
  questions: [
    { id: 'q-1', category: 'Nostalji', text: 'Tamagotchi nedir?', choices: ['Sanal evcil hayvan', 'Tatlı'], correctIndex: 0 },
  ],
}

type Handler = (init: RequestInit | undefined) => Response

/** "METOT /adres" → yanıt. Eşleşmeyen istek testi açıkça düşürür. */
function mockApi(routes: Record<string, Handler>) {
  const fetchMock = vi.fn<typeof fetch>(async (input, init) => {
    const key = `${init?.method ?? 'GET'} ${String(input)}`
    const handler = routes[key]
    if (!handler) throw new Error(`Beklenmeyen istek: ${key}`)
    return handler(init)
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function bodyOf(fetchMock: ReturnType<typeof mockApi>, key: string) {
  const call = fetchMock.mock.calls.find(([input, init]) => `${init?.method ?? 'GET'} ${String(input)}` === key)
  return call ? JSON.parse(String(call[1]?.body)) : undefined
}

describe('Paket editörü', () => {
  beforeEach(() => {
    vi.unstubAllGlobals()
  })

  it('yeni paket oluşturur ve listeye döner', async () => {
    const fetchMock = mockApi({
      'POST /api/packs': () => jsonResponse({ ...existing, id: 'p-new' }, 201),
      'GET /api/packs': () => jsonResponse([]),
    })
    const user = userEvent.setup()
    const { router } = renderApp('/packs/new')

    await user.type(screen.getByLabelText('Başlık'), '  Ofis esprileri ')
    const question = screen.getByRole('group', { name: 'Soru 1' })
    await user.type(within(question).getByLabelText('Soru metni'), 'Kahve makinesini kim bozdu?')
    await user.type(within(question).getByLabelText('Şık 1'), 'Ahmet')
    await user.type(within(question).getByLabelText('Şık 2'), 'Ayşe')
    await user.click(within(question).getByRole('button', { name: '+ Şık ekle' }))
    await user.type(within(question).getByLabelText('Şık 3'), 'Makinenin kendisi')
    await user.click(within(question).getByRole('radio', { name: 'Şık 3 doğru cevap' }))
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/packs'))
    expect(bodyOf(fetchMock, 'POST /api/packs')).toEqual({
      title: 'Ofis esprileri',
      description: null,
      questions: [
        {
          category: null,
          text: 'Kahve makinesini kim bozdu?',
          choices: ['Ahmet', 'Ayşe', 'Makinenin kendisi'],
          correctIndex: 2,
        },
      ],
    })
  })

  it('eksik alanlarda hataları gösterir ve istek göndermez', async () => {
    const fetchMock = mockApi({})
    const user = userEvent.setup()
    renderApp('/packs/new')

    const question = screen.getByRole('group', { name: 'Soru 1' })
    await user.type(within(question).getByLabelText('Şık 1'), 'Aynı')
    await user.type(within(question).getByLabelText('Şık 2'), 'aynı')
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(screen.getByLabelText('Başlık')).toHaveAccessibleDescription('Başlık zorunlu.')
    expect(within(question).getByLabelText('Soru metni')).toHaveAccessibleDescription('Soru metni zorunlu.')
    expect(within(question).getByText('Aynı şık iki kez yazılamaz.')).toBeInTheDocument()
    expect(screen.getByRole('alert')).toHaveTextContent('işaretli alanları düzelt')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('sunucunun doğrulama hatasını ilgili alanın altında gösterir', async () => {
    mockApi({
      'POST /api/packs': () =>
        jsonResponse(
          { title: 'One or more validation errors occurred.', status: 400, errors: { 'Questions[0].Text': ['Sunucu bu soruyu beğenmedi.'] } },
          400,
        ),
    })
    const user = userEvent.setup()
    renderApp('/packs/new')

    await user.type(screen.getByLabelText('Başlık'), 'Paket')
    const question = screen.getByRole('group', { name: 'Soru 1' })
    await user.type(within(question).getByLabelText('Soru metni'), 'Soru?')
    await user.type(within(question).getByLabelText('Şık 1'), 'A')
    await user.type(within(question).getByLabelText('Şık 2'), 'B')
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    expect(await within(question).findByText('Sunucu bu soruyu beğenmedi.')).toBeInTheDocument()
    expect(within(question).getByLabelText('Soru metni')).toHaveAccessibleDescription('Sunucu bu soruyu beğenmedi.')
  })

  it('var olan paketi yükler ve değişikliği PUT ile kaydeder', async () => {
    const fetchMock = mockApi({
      'GET /api/packs/p-1': () => jsonResponse(existing),
      'PUT /api/packs/p-1': (init) => jsonResponse({ ...existing, ...JSON.parse(String(init?.body)) }),
      'GET /api/packs': () => jsonResponse([]),
    })
    const user = userEvent.setup()
    const { router } = renderApp('/packs/p-1/edit')

    const title = await screen.findByLabelText('Başlık')
    expect(title).toHaveValue('Doksanlar')
    await user.clear(title)
    await user.type(title, 'Doksanlar ve ikibinler')
    await user.click(screen.getByRole('button', { name: 'Kaydet' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/packs'))
    const body = bodyOf(fetchMock, 'PUT /api/packs/p-1')
    expect(body.title).toBe('Doksanlar ve ikibinler')
    expect(body.questions[0].choices).toEqual(['Sanal evcil hayvan', 'Tatlı'])
  })

  it('silmeden önce onay ister; onaylanınca siler', async () => {
    const fetchMock = mockApi({
      'GET /api/packs/p-1': () => jsonResponse(existing),
      'DELETE /api/packs/p-1': () => new Response(null, { status: 204 }),
      'GET /api/packs': () => jsonResponse([]),
    })
    const user = userEvent.setup()
    const { router } = renderApp('/packs/p-1/edit')

    await user.click(await screen.findByRole('button', { name: 'Paketi sil' }))
    const dialog = screen.getByRole('alertdialog', { name: 'Paket silinsin mi?' })
    await user.click(within(dialog).getByRole('button', { name: 'Vazgeç' }))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalledWith('/api/packs/p-1', expect.objectContaining({ method: 'DELETE' }))

    await user.click(screen.getByRole('button', { name: 'Paketi sil' }))
    await user.click(screen.getByRole('button', { name: 'Evet, sil' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/packs'))
    expect(fetchMock).toHaveBeenCalledWith('/api/packs/p-1', expect.objectContaining({ method: 'DELETE' }))
  })

  it('kaydedilmemiş değişiklik varken sayfadan çıkmadan önce sorar', async () => {
    mockApi({ 'GET /api/questions/random': () => jsonResponse({}, 500) })
    const user = userEvent.setup()
    const { router } = renderApp('/packs/new')

    await user.type(screen.getByLabelText('Başlık'), 'Yarım kalan paket')
    await user.click(screen.getByRole('link', { name: 'Oyna' }))

    const dialog = screen.getByRole('alertdialog', { name: 'Kaydedilmemiş değişiklikler var' })
    await user.click(within(dialog).getByRole('button', { name: 'Düzenlemeye devam et' }))
    expect(router.state.location.pathname).toBe('/packs/new')
    expect(screen.getByLabelText('Başlık')).toHaveValue('Yarım kalan paket')

    await user.click(screen.getByRole('link', { name: 'Oyna' }))
    await user.click(screen.getByRole('button', { name: 'Çık' }))
    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
  })

  it('değişiklik yokken sormadan çıkar', async () => {
    mockApi({ 'GET /api/packs': () => jsonResponse([]) })
    const user = userEvent.setup()
    const { router } = renderApp('/packs/new')

    await user.click(screen.getByRole('link', { name: 'Vazgeç' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/packs'))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
  })
})
