using UnityEngine;

namespace FlappyBird
{
  public enum ControlMode
  {
    Player,
    HeuristicBot,
    RandomBot,
  }

  public static class ControlModeInfo
  {
    public static string Name(ControlMode mode) => mode switch
    {
      ControlMode.HeuristicBot => "BOT heurystyczny",
      ControlMode.RandomBot => "BOT losowy",
      _ => "Gracz",
    };

    public static ControlMode Next(ControlMode mode) => (ControlMode)(((int)mode + 1) % 3);
  }

  /// <summary>
  /// Agent bazowy (baseline do porównania z agentem uczącym się). Korzysta z tej samej obserwacji co agent RL
  /// i wykonuje tę samą akcję: skok (1) albo brak skoku (0) w każdej klatce.
  ///  • heurystyczny: leci do środka szczeliny najbliższej rury; skacze, gdy ptak spadnie poniżej celu
  ///    pomniejszonego o margines (uwzględnia ruch szczeliny i ograniczenia sufitu/podłoża),
  ///  • losowy: skacze z losowym prawdopodobieństwem (średnio kilka razy na sekundę) — dolna granica.
  /// </summary>
  public sealed class BotPilot
  {
    // Skok daje v²/2g ≈ 0,7 j. wzniesienia; margines dobrany tak, by ptak oscylował wokół środka szczeliny.
    private const float Margin = 0.3f;
    private const float RandomFlapsPerSecond = 2.4f;

    private readonly ControlMode _mode;

    public BotPilot(ControlMode mode)
    {
      _mode = mode;
    }

    private PipePair _lastPipe;
    private float _subGapSign;

    /// <summary>
    /// Wysokość, w którą bot celuje dla danego słupa: zwykle środek szczeliny; dla "Podwójnego" (blok pośrodku)
    /// środek wybranej (bliższej) z dwóch mniejszych szczelin; dla "Śmigła" wolna strefa nad albo pod belką,
    /// liczona z przewidywanego położenia belki w czasie przelotu.
    /// </summary>
    private float AimAt(PipePair pipe, Vector3 bird)
    {
      var center = pipe.GapCenterY + (pipe.GapVelocityY * 0.25f);
      if (pipe != _lastPipe)
      {
        _lastPipe = pipe;
        _subGapSign = 0f;
      }

      const float clearance = 0.36f; // promień ptaka + zapas

      if (pipe.Type == PipeType.Double)
      {
        // Blok o półwysokości 0,55 dzieli szczelinę na dwie; celuj w środek tej bliższej ptakowi.
        var half = pipe.GapHeight * 0.5f;
        var offset = 0.55f + ((half - 0.55f) * 0.5f);
        if (_subGapSign == 0f)
        {
          _subGapSign = bird.y >= pipe.GapCenterY ? 1f : -1f;
        }

        return pipe.GapCenterY + (_subGapSign * offset);
      }

      if (pipe.Type == PipeType.Rotor && pipe.Rotor != null)
      {
        var spinner = pipe.Rotor.GetComponent<Spinner>();
        var omega = spinner != null ? spinner.ZSpeed : 0f;
        var angle0 = pipe.Rotor.localEulerAngles.z;
        var scroll = Mathf.Max(0.5f, GameWorld.ScrollSpeed);
        var dx = pipe.transform.position.x - bird.x;
        var reach = pipe.HalfWidth + 0.35f;
        var t0 = Mathf.Max(0f, (dx - reach) / scroll);
        var t1 = Mathf.Max(t0 + 0.05f, (dx + reach) / scroll);

        // Najgorszy przypadek: największy pionowy zasięg belki podczas przelotu (7 próbek).
        var worst = 0f;
        for (var i = 0; i <= 6; i++)
        {
          var rad = (angle0 + (omega * Mathf.Lerp(t0, t1, i / 6f))) * Mathf.Deg2Rad;
          worst = Mathf.Max(worst, (0.525f * Mathf.Abs(Mathf.Sin(rad))) + 0.21f);
        }

        var top = pipe.GapCenterY + (pipe.GapHeight * 0.5f) - clearance;
        var bottom = pipe.GapCenterY - (pipe.GapHeight * 0.5f) + clearance;
        var upperLow = pipe.GapCenterY + worst + clearance;
        var lowerHigh = pipe.GapCenterY - worst - clearance;
        var upper = top - upperLow;
        var lower = lowerHigh - bottom;
        if (upper < 0.3f && lower < 0.3f)
        {
          return pipe.GapCenterY;
        }

        // Wybierz większą wolną strefę i leć w jej środek (preferuj górną, gdy podobne — dalej od podłoża).
        return upper >= lower - 0.1f ? (upperLow + top) * 0.5f : (bottom + lowerHigh) * 0.5f;
      }

      return center;
    }

    /// <summary>Decyzja w tej klatce: true = skok.</summary>
    public bool Decide(GameManager manager, float dt)
    {
      var bird = manager.Bird;
      if (bird == null)
      {
        return false;
      }

      if (_mode == ControlMode.RandomBot)
      {
        return Random.value < RandomFlapsPerSecond * dt;
      }

      var pos = bird.transform.position;
      var spawner = manager.Spawner;
      var pipe = spawner != null ? spawner.GetNearestPipeAhead(pos.x) : null;

      var target = (GameWorld.GroundTopY + GameWorld.CeilingBottomY) * 0.5f;
      if (pipe != null)
      {
        target = AimAt(pipe, pos);
      }

      var floor = GameWorld.GroundTopY + 0.65f;
      var ceiling = GameWorld.CeilingBottomY - 0.85f;
      target = Mathf.Clamp(target, floor, ceiling);

      return pos.y < target - Margin && bird.VerticalVelocity < 1.5f;
    }
  }
}
