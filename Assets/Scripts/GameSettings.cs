using UnityEngine;

namespace FlappyBird
{
  /// <summary>Ustawienia gracza z menu (zapisywane w PlayerPrefs).</summary>
  public static class GameSettings
  {
    private const string KeyTestHp = "FlappyBirdArena.Test100Hp";
    private const string KeyPitstops = "FlappyBirdArena.Pitstops";
    private const string KeyControl = "FlappyBirdArena.Control";
    private const string KeySeason = "FlappyBirdArena.StartSeason";

    /// <summary>TEST: 100 HP zamiast 3.</summary>
    public static bool Test100Hp
    {
      get => PlayerPrefs.GetInt(KeyTestHp, 0) == 1;
      set => PlayerPrefs.SetInt(KeyTestHp, value ? 1 : 0);
    }

    public static bool Pitstops
    {
      get => PlayerPrefs.GetInt(KeyPitstops, 1) == 1;
      set => PlayerPrefs.SetInt(KeyPitstops, value ? 1 : 0);
    }

    public static Season StartSeason
    {
      get => (Season)Mathf.Clamp(PlayerPrefs.GetInt(KeySeason, 0), 0, 3);
      set => PlayerPrefs.SetInt(KeySeason, (int)value);
    }

    /// <summary>Kto steruje ptakiem: gracz, bot heurystyczny albo bot losowy.</summary>
    public static ControlMode Control
    {
      get => (ControlMode)Mathf.Clamp(PlayerPrefs.GetInt(KeyControl, 0), 0, 2);
      set => PlayerPrefs.SetInt(KeyControl, (int)value);
    }

    public static void Save() => PlayerPrefs.Save();
  }
}
