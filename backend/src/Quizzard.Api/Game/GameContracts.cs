using Quizzard.Api.Rooms;

namespace Quizzard.Api.Game;

/// <summary>
/// Yeni soru. Doğru cevap yok. Geri sayım için istemci kendi saatine değil <see cref="ServerTime"/>'a
/// bakar: aradaki farkı hesaplayıp <see cref="EndsAt"/>'e göre sayar.
/// </summary>
public sealed record QuestionView(
    int Index,
    int Total,
    string Category,
    string Text,
    IReadOnlyList<string> Choices,
    DateTimeOffset StartedAt,
    DateTimeOffset EndsAt,
    DateTimeOffset ServerTime);

/// <summary>
/// Biri cevapladı: kim olduğu (host ekranında kuklası kalksın diye) ve toplam sayı. Ne dediği değil.
/// </summary>
public sealed record AnswerProgress(int QuestionIndex, Guid PlayerId, int Answered, int Players);

/// <summary>Bir oyuncunun bu sorudaki sonucu. Cevap vermediyse <see cref="Choice"/> boştur.</summary>
public sealed record PlayerResult(Guid PlayerId, int? Choice, bool Correct, int Points, int Score);

/// <summary>Cevap gösterimi: doğru şık, şık başına kaç kişi, herkesin sonucu.</summary>
public sealed record RevealView(
    int Index,
    int CorrectIndex,
    IReadOnlyList<int> Distribution,
    IReadOnlyList<PlayerResult> Results);

/// <summary>
/// Sıralamadaki bir oyuncu. <see cref="PreviousRank"/>: bu sorudan önceki derecesi; büyükse oyuncu yükselmiştir
/// (ekranda vurgulanır).
/// </summary>
/// <summary>
/// Odaya (yeniden) bağlanan istemcinin kaldığı yerden devam etmesi için oyunun o anki aşaması.
/// Aşamaya göre <see cref="Question"/>, <see cref="Reveal"/> ya da <see cref="Scoreboard"/> doludur.
/// <see cref="MyChoice"/> ve <see cref="MyScore"/> yalnızca oyuncu için anlamlıdır (host için boş/0).
/// </summary>
public sealed record GameSnapshot(
    string Phase,
    QuestionView? Question,
    IReadOnlyList<Guid> AnsweredIds,
    int? MyChoice,
    RevealView? Reveal,
    ScoreboardView? Scoreboard,
    int MyScore);

/// <summary><c>JoinRoom</c>'un cevabı: lobi ve (oyun sürüyorsa) oyunun anlık görüntüsü.</summary>
public sealed record RoomSnapshot(LobbyState Lobby, GameSnapshot? Game);

public sealed record Standing(Guid PlayerId, string Nickname, int Score, int Rank, int PreviousRank);

/// <summary>Ara skor tablosu; son sorudan sonra <see cref="IsFinal"/> ile podyum.</summary>
public sealed record ScoreboardView(int AfterQuestion, int Total, bool IsFinal, IReadOnlyList<Standing> Standings);
