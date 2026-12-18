using System.Text;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Efekty aktywowane przez znajdźki (zmienne warunki rozgrywki z raportu).
  /// Każdy efekt działa przez określony czas; ponowne zebranie odnawia czas.
  /// </summary>
  public sealed class ActiveEffects
  {
    public const float WideGapBonus = 0.8f;
    public const float FastMultiplier = 1.45f;
    public const float SlowMultiplier = 0.65f;

    private readonly float[] _remaining = new float[PickupInfo.KindCount];

    public bool WideGap => Remaining(PickupKind.WideGap) > 0f;
    public bool MovingPipes => Remaining(PickupKind.MovingPipes) > 0f;
    public bool RandomLayout => Remaining(PickupKind.RandomLayout) > 0f;
    public bool Shield => Remaining(PickupKind.Shield) > 0f;
    public bool Ghost => Remaining(PickupKind.Ghost) > 0f;
    public bool Mini => Remaining(PickupKind.Mini) > 0f;

    /// <summary>Zużywa efekt (np. tarcza po zablokowaniu uderzenia).</summary>
    public void Consume(PickupKind kind) => _remaining[(int)kind] = 0f;

    /// <summary>Łączny mnożnik punktów od aktywnych efektów (iloczyn mnożników).</summary>
    public float ScoreMultiplier
    {
      get
      {
        var total = 1f;
        for (var i = 0; i < _remaining.Length; i++)
        {
          if (_remaining[i] > 0f)
          {
            total *= PickupInfo.ScoreMultiplier((PickupKind)i);
          }
        }

        return total;
      }
    }

    public float Remaining(PickupKind kind) => _remaining[(int)kind];

    /// <summary>Docelowy mnożnik prędkości gry (zmienna prędkość rozgrywki).</summary>
    public float TargetSpeedMultiplier
    {
      get
      {
        if (Remaining(PickupKind.SpeedUp) > 0f)
        {
          return FastMultiplier;
        }

        return Remaining(PickupKind.SlowDown) > 0f ? SlowMultiplier : 1f;
      }
    }

    public void Activate(PickupKind kind)
    {
      var duration = PickupInfo.Duration(kind);
      if (duration <= 0f)
      {
        return;
      }

      // Przyspieszenie i spowolnienie wykluczają się.
      if (kind == PickupKind.SpeedUp)
      {
        _remaining[(int)PickupKind.SlowDown] = 0f;
      }
      else if (kind == PickupKind.SlowDown)
      {
        _remaining[(int)PickupKind.SpeedUp] = 0f;
      }

      _remaining[(int)kind] = duration;
    }

    public void Tick(float dt)
    {
      for (var i = 0; i < _remaining.Length; i++)
      {
        _remaining[i] = Mathf.Max(0f, _remaining[i] - dt);
      }
    }

    public void Clear()
    {
      for (var i = 0; i < _remaining.Length; i++)
      {
        _remaining[i] = 0f;
      }
    }

    /// <summary>Lista aktywnych efektów do HUD (rich text).</summary>
    public string Describe()
    {
      var sb = new StringBuilder();
      for (var i = 0; i < _remaining.Length; i++)
      {
        if (_remaining[i] <= 0f)
        {
          continue;
        }

        var kind = (PickupKind)i;
        var hex = ColorUtility.ToHtmlStringRGB(PickupInfo.Color(kind));
        var mult = PickupInfo.ScoreMultiplier(kind);
        var bonus = mult > 1f ? $"  (punkty ×{mult:0.#})" : string.Empty;
        sb.Append($"<color=#{hex}>{PickupInfo.Name(kind)}{bonus}  {_remaining[i]:0.0} s</color>\n");
      }

      return sb.ToString();
    }

    /// <summary>Wektor pozostałego czasu efektów (0..1) — do obserwacji agenta RL.</summary>
    public float Normalized(PickupKind kind)
    {
      var duration = PickupInfo.Duration(kind);
      return duration > 0f ? Remaining(kind) / duration : 0f;
    }
  }
}
