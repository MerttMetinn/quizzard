// Backend sözleşmesi (Quizzard.Api/Rooms/RoomContracts.cs ile senkron tutulmalı).
import { sendJson } from './http'

export interface CreateRoomResponse {
  code: string
  hostToken: string
  packId: string
  packTitle: string
}

export interface JoinRoomResponse {
  playerId: string
  playerToken: string
  nickname: string
  roomCode: string
}

export interface LobbyPlayer {
  id: string
  nickname: string
  /** Şu an açık bir canlı bağlantısı var mı; yoksa host ekranında soluk görünür. */
  connected: boolean
}

export interface LobbyState {
  code: string
  packTitle: string
  /** "lobby", "question", "reveal", "scoreboard" ya da "podium" (backend: Game/GameStore.cs, GamePhase). */
  phase: string
  maxPlayers: number
  players: LobbyPlayer[]
}

export const nicknameMaxLength = 16
export const roomCodeLength = 6

export function createRoom(packId: string): Promise<CreateRoomResponse> {
  return sendJson<CreateRoomResponse>('/api/rooms', 'POST', { packId })
}

export function joinRoom(code: string, nickname: string): Promise<JoinRoomResponse> {
  return sendJson<JoinRoomResponse>(`/api/rooms/${encodeURIComponent(code)}/players`, 'POST', { nickname })
}
