namespace FlappyBird
{
  /// <summary>
  /// Wspólne granice świata i tempo przewijania.
  /// Rozgrywka (fizyka 2D) odbywa się w płaszczyźnie XY dla Z = 0,
  /// a elementy 3D otoczenia są rozstawione wzdłuż osi Z.
  /// </summary>
  public static class GameWorld
  {
    public const float GroundTopY = -3.4f;
    public const float CeilingBottomY = 4.6f;
    public const float BaseScrollSpeed = 2.6f;
    public const float BirdX = -1.2f;

    /// <summary>Wysokość ptaka siedzącego w gnieździe (start epizodu).</summary>
    public const float BirdStartY = -1.2f;

    /// <summary>Mnożnik prędkości gry (zmienna prędkość rozgrywki — patrz Difficulty).</summary>
    public static float SpeedMultiplier = 1f;

    /// <summary>Aktualna prędkość przewijania świata i rur.</summary>
    public static float ScrollSpeed => BaseScrollSpeed * SpeedMultiplier;

    /// <summary>X, w którym pojawiają się rury (poza kadrem). Ustawiane przez GameBootstrap wg kamery.</summary>
    public static float PipeSpawnX = 11f;

    /// <summary>X, za którym rury są usuwane (poza kadrem po lewej).</summary>
    public static float PipeDespawnX = -13f;
  }
}
