/**
 * Bir odadaki kimliğimiz (host ya da oyuncu token'ı). Tarayıcıda saklanır: sayfa yenilenince aynı kişi
 * olarak geri dönülür (ADR 0003). Token yalnızca bu cihazda durur; sunucu onun hash'ini bilir.
 */
export type RoomSession =
  | { role: 'host'; code: string; token: string }
  | { role: 'player'; code: string; token: string; playerId: string; nickname: string }

type Role = RoomSession['role']

// Rol anahtarın parçası: aynı tarayıcıda hem odayı açıp hem katılmak, host kimliğini ezmesin.
const key = (code: string, role: Role) => `quizzard.oda.${code.toUpperCase()}.${role}`

export function saveSession(session: RoomSession) {
  try {
    localStorage.setItem(key(session.code, session.role), JSON.stringify(session))
  } catch {
    // Gizli sekme vb.: oturum bu sayfada yaşar ama yenilemede kaybolur.
  }
}

export function loadSession<R extends Role>(code: string, role: R): Extract<RoomSession, { role: R }> | null {
  try {
    const raw = localStorage.getItem(key(code, role))
    return raw ? (JSON.parse(raw) as Extract<RoomSession, { role: R }>) : null
  } catch {
    return null
  }
}

export function clearSession(code: string, role: Role) {
  try {
    localStorage.removeItem(key(code, role))
  } catch {
    // yok sayılır
  }
}
