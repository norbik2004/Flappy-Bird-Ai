using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Para rur (góra + dół) przesuwająca się w lewo z aktualną prędkością gry.
  /// Szczelina może się płynnie poszerzać (efekt "Szeroka szczelina") i poruszać
  /// w pionie (efekt "Ruchome rury"). Punkt za przejście szczeliny.
  /// </summary>
  public sealed class PipePair : MonoBehaviour
  {
    private float _baseCenterY;
    private float _baseGap;
    private float _gapBonus;
    private float _targetGapBonus;
    private float _amplitude;
    private float _frequency;
    private float _pulseAmplitude;
    private float _pulseFrequency;
    private float _age;
    private float _phase;
    private float _time;
    private bool _scored;
    private Transform _bird;
    private Transform _movingPart;
    private Transform _top;
    private Transform _bottom;

    /// <summary>Aktualna wysokość środka szczeliny (uwzględnia ruch).</summary>
    public float GapCenterY => _baseCenterY + Offset(_time);

    /// <summary>Prędkość pionowa szczeliny (0 dla rur nieruchomych).</summary>
    public float GapVelocityY => _amplitude * _frequency * Mathf.PI * 2f * Mathf.Cos(Angle(_time));

    public PipeType Type { get; private set; }

    /// <summary>Obracająca się belka (tylko słup typu Śmigło), inaczej null.</summary>
    public Transform Rotor { get; set; }
    public float GapHeight => _baseGap + _gapBonus + Pulse(_age);
    public float BaseCenterY => _baseCenterY;
    public bool IsMoving => _amplitude > 0f;
    public bool IsScored => _scored;

    /// <summary>Połowa szerokości pary rur (z kołnierzem).</summary>
    public float HalfWidth { get; private set; } = 0.7f;

    public void Configure(PipeType type, float gapCenterY, float gapHeight, Transform bird, Transform movingPart, Transform top, Transform bottom, float halfWidth)
    {
      Type = type;
      _baseCenterY = gapCenterY;
      _baseGap = gapHeight;
      _bird = bird;
      _movingPart = movingPart;
      _top = top;
      _bottom = bottom;
      HalfWidth = halfWidth;
      _phase = Random.Range(0f, Mathf.PI * 2f);
      _scored = false;
      ApplyTransforms();
    }

    /// <summary>Pulsująca szczelina: szerokość oscyluje wokół wartości bazowej.</summary>
    public void SetPulse(float amplitude, float frequency)
    {
      _pulseAmplitude = amplitude;
      _pulseFrequency = frequency;
      ApplyTransforms();
    }

    private float Pulse(float t) => _pulseAmplitude > 0f ? Mathf.Sin(t * _pulseFrequency * Mathf.PI * 2f) * _pulseAmplitude : 0f;

    /// <summary>Docelowe poszerzenie szczeliny (animowane płynnie).</summary>
    public void SetGapBonus(float bonus, bool instant = false)
    {
      _targetGapBonus = bonus;
      if (instant)
      {
        _gapBonus = bonus;
        ApplyTransforms();
      }
    }

    /// <summary>
    /// Włącza ruch pionowy szczeliny. Amplituda jest ograniczana tak, by szczelina
    /// zawsze mieściła się między podłożem a sufitem.
    /// </summary>
    public bool SetMotion(float amplitude, float frequency, Color tint)
    {
      var halfGap = (_baseGap + _targetGapBonus + _pulseAmplitude) * 0.5f;
      var room = Mathf.Min(
        _baseCenterY - (GameWorld.GroundTopY + halfGap + 0.5f),
        (GameWorld.CeilingBottomY - halfGap - 0.3f) - _baseCenterY);
      amplitude = Mathf.Min(amplitude, room);
      if (amplitude < 0.2f || IsMoving)
      {
        return false;
      }

      _amplitude = amplitude;
      _frequency = frequency;
      _time = 0f;
      _phase = 0f; // start od środka — brak skoku pozycji
      if (Type == PipeType.Classic)
      {
        Tint(tint); // pozostałe typy zachowują swój kolor
      }

      return true;
    }

    private void Tint(Color color)
    {
      var body = ArtLibrary.StylizedFixed(color, null, 0.35f);
      var cap = ArtLibrary.StylizedFixed(Color.Lerp(color, Color.white, 0.18f), null, 0.4f);
      foreach (var r in GetComponentsInChildren<MeshRenderer>())
      {
        if (r.name == "Body")
        {
          r.sharedMaterial = body;
        }
        else if (r.name == "pipe" || r.name == "Cap")
        {
          r.sharedMaterial = cap;
        }
      }
    }

    private float Angle(float t) => (t * _frequency * Mathf.PI * 2f) + _phase;

    private float Offset(float t) => _amplitude > 0f ? Mathf.Sin(Angle(t)) * _amplitude : 0f;

    private void ApplyTransforms()
    {
      if (_movingPart != null)
      {
        _movingPart.localPosition = new Vector3(0f, Offset(_time), 0f);
      }

      if (_top != null)
      {
        _top.localPosition = new Vector3(0f, (_gapBonus + Pulse(_age)) * 0.5f, 0f);
      }

      if (_bottom != null)
      {
        _bottom.localPosition = new Vector3(0f, -(_gapBonus + Pulse(_age)) * 0.5f, 0f);
      }
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      if (manager == null || !manager.IsWorldMoving)
      {
        return;
      }

      var dt = Time.deltaTime;
      _age += dt;
      if (_amplitude > 0f)
      {
        _time += dt;
      }

      _gapBonus = Mathf.MoveTowards(_gapBonus, _targetGapBonus, dt * 1.5f);
      ApplyTransforms();
      transform.position += Vector3.left * (GameWorld.ScrollSpeed * dt);

      if (!_scored && manager.IsPlaying && _bird != null && transform.position.x < _bird.position.x)
      {
        _scored = true;
        manager.RegisterPipePassed(this);
      }

      if (transform.position.x < GameWorld.PipeDespawnX)
      {
        Destroy(gameObject);
      }
    }
  }
}
