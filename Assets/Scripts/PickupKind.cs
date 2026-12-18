using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Rodzaje znajdziek. Cztery pierwsze odpowiadają zmiennym warunkom gry z raportu:
  /// szerokość szczelin, ruchome przeszkody, zmienna prędkość, losowe rozmieszczenie.
  /// </summary>
  public enum PickupKind
  {
    WideGap = 0,
    MovingPipes = 1,
    SpeedUp = 2,
    SlowDown = 3,
    RandomLayout = 4,
    Heart = 5,
    Coin = 6,
    DoubleScore = 7,
    Shield = 8,
    Ghost = 9,
    Mini = 10,
    Diamond = 11,
  }

  public static class PickupInfo
  {
    public const int KindCount = 12;

    public static string Name(PickupKind kind) => kind switch
    {
      PickupKind.WideGap => "Szeroka szczelina",
      PickupKind.MovingPipes => "Ruchome rury",
      PickupKind.SpeedUp => "Przyspieszenie",
      PickupKind.SlowDown => "Spowolnienie",
      PickupKind.RandomLayout => "Losowe przeszkody",
      PickupKind.Heart => "+1 HP",
      PickupKind.Coin => "Złota gwiazdka",
      PickupKind.DoubleScore => "Podwójne punkty",
      PickupKind.Shield => "Tarcza",
      PickupKind.Ghost => "Widmo",
      PickupKind.Mini => "Mały ptak",
      PickupKind.Diamond => "Diament",
      _ => kind.ToString(),
    };

    public static Color Color(PickupKind kind) => kind switch
    {
      PickupKind.WideGap => new Color(0.3f, 0.85f, 0.35f),
      PickupKind.MovingPipes => new Color(1f, 0.55f, 0.15f),
      PickupKind.SpeedUp => new Color(0.95f, 0.25f, 0.2f),
      PickupKind.SlowDown => new Color(0.3f, 0.6f, 1f),
      PickupKind.RandomLayout => new Color(0.65f, 0.35f, 0.95f),
      PickupKind.Heart => new Color(1f, 0.35f, 0.5f),
      PickupKind.Coin => new Color(1f, 0.82f, 0.2f),
      PickupKind.DoubleScore => new Color(1f, 0.9f, 0.35f),
      PickupKind.Shield => new Color(0.25f, 0.85f, 0.95f),
      PickupKind.Ghost => new Color(0.88f, 0.9f, 1f),
      PickupKind.Mini => new Color(0.4f, 0.9f, 0.65f),
      PickupKind.Diamond => new Color(0.65f, 0.95f, 1f),
      _ => UnityEngine.Color.white,
    };

    /// <summary>Czas działania efektu w sekundach (0 = efekt natychmiastowy).</summary>
    public static float Duration(PickupKind kind) => kind switch
    {
      PickupKind.WideGap => 8f,
      PickupKind.MovingPipes => 8f,
      PickupKind.SpeedUp => 6f,
      PickupKind.SlowDown => 6f,
      PickupKind.RandomLayout => 8f,
      PickupKind.DoubleScore => 10f,
      PickupKind.Shield => 20f,
      PickupKind.Ghost => 6f,
      PickupKind.Mini => 9f,
      _ => 0f,
    };

    /// <summary>Czy efekt pomaga graczowi (do kolorowania komunikatu).</summary>
    public static bool IsGood(PickupKind kind) =>
      kind is PickupKind.WideGap or PickupKind.SlowDown or PickupKind.Heart or PickupKind.Coin or PickupKind.DoubleScore
        or PickupKind.Shield or PickupKind.Ghost or PickupKind.Mini or PickupKind.Diamond;

    /// <summary>Punkty natychmiastowe za zebranie (0 = brak).</summary>
    public static int BonusPoints(PickupKind kind) => kind switch
    {
      PickupKind.Coin => 15,
      PickupKind.Diamond => 40,
      _ => 0,
    };

    /// <summary>
    /// Mnożnik punktów za słupy w czasie działania efektu. Ryzykowne efekty płacą więcej,
    /// pomocne nie zmieniają punktacji.
    /// </summary>
    public static float ScoreMultiplier(PickupKind kind) => kind switch
    {
      PickupKind.SpeedUp => 2f,
      PickupKind.MovingPipes => 1.5f,
      PickupKind.RandomLayout => 1.5f,
      PickupKind.DoubleScore => 2f,
      _ => 1f,
    };
  }
}
