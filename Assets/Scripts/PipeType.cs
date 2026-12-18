using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Rodzaje słupów. Odpowiadają warunkom z raportu: zmienna szerokość szczeliny
  /// (wąska, pulsująca), ruchome przeszkody oraz "inne obiekty stanowiące przeszkodę"
  /// (blok pośrodku, obracająca się belka). Trudniejsze słupy dają więcej punktów.
  /// </summary>
  public enum PipeType
  {
    Classic = 0,
    Narrow = 1,
    Moving = 2,
    Pulsing = 3,
    Double = 4,
    Rotor = 5,
  }

  public static class PipeInfo
  {
    public const int TypeCount = 6;

    public static string Name(PipeType type) => type switch
    {
      PipeType.Classic => "Klasyczny",
      PipeType.Narrow => "Wąski",
      PipeType.Moving => "Ruchomy",
      PipeType.Pulsing => "Pulsujący",
      PipeType.Double => "Podwójny",
      PipeType.Rotor => "Śmigło",
      _ => type.ToString(),
    };

    /// <summary>Punkty bazowe za przelot przez szczelinę tego typu.</summary>
    public static int BasePoints(PipeType type) => type switch
    {
      PipeType.Classic => 1,
      PipeType.Narrow => 2,
      PipeType.Moving => 2,
      PipeType.Pulsing => 3,
      PipeType.Double => 3,
      PipeType.Rotor => 3,
      _ => 1,
    };

    public static Color Color(PipeType type) => type switch
    {
      PipeType.Classic => new Color(0.36f, 0.78f, 0.27f),
      PipeType.Narrow => new Color(0.86f, 0.27f, 0.27f),
      PipeType.Moving => new Color(0.95f, 0.55f, 0.2f),
      PipeType.Pulsing => new Color(0.62f, 0.42f, 0.92f),
      PipeType.Double => new Color(0.22f, 0.74f, 0.8f),
      PipeType.Rotor => new Color(0.92f, 0.76f, 0.2f),
      _ => UnityEngine.Color.white,
    };

    /// <summary>Od której pary (licząc od startu) typ może się pojawić.</summary>
    public static int UnlockPair(PipeType type) => type switch
    {
      PipeType.Classic => 0,
      PipeType.Narrow => 3,
      PipeType.Moving => 5,
      PipeType.Pulsing => 8,
      PipeType.Double => 11,
      PipeType.Rotor => 14,
      _ => 0,
    };
  }
}
