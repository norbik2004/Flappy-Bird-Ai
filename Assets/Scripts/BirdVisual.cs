using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Wygląd ptaka 3D: pochylenie wg prędkości, "squash &amp; stretch" przy skoku,
  /// machanie dwusegmentowymi skrzydłami, unoszenie się na ekranie startowym,
  /// miganie po utracie HP i opadanie po śmierci.
  /// Fizyka pozostaje 2D — ten komponent rusza tylko obiektem "Visual".
  /// </summary>
  [RequireComponent(typeof(BirdController))]
  public sealed class BirdVisual : MonoBehaviour
  {
    [SerializeField] private float maxTiltUp = 28f;
    [SerializeField] private float maxTiltDown = -75f;
    [SerializeField] private float tiltSpeed = 9f;
    [SerializeField] private float facingYaw = 110f;

    private BirdController _bird;
    private Transform _visual;
    private WingBuilder.Wing[] _wings = System.Array.Empty<WingBuilder.Wing>();
    private Renderer[] _renderers = System.Array.Empty<Renderer>();
    private float _modelPitch;
    private float _tilt;
    private float _squash;
    private float _size = 1f;
    private Transform _bubble;
    private Material _bubbleMaterial;
    private float _wingPhase;
    private float _wingBoost;
    private float _hitShake;
    private float _perch = 1f; // 1 = siedzi w gnieździe, 0 = leci
    private GameManager _manager;

    /// <param name="visual">Obiekt obracany/skalowany (dziecko ptaka).</param>
    /// <param name="wings">Skrzydła na zawiasach (mogą być puste).</param>
    /// <param name="modelPitch">Stałe pochylenie modelu (model w pozie siedzącej -> poza lotu).</param>
    public void Configure(Transform visual, WingBuilder.Wing[] wings, float modelPitch)
    {
      _visual = visual;
      _wings = wings ?? System.Array.Empty<WingBuilder.Wing>();
      _modelPitch = modelPitch;
      _renderers = visual.GetComponentsInChildren<Renderer>(true);
    }

    private void Awake()
    {
      _bird = GetComponent<BirdController>();
      _bird.Flapped += OnFlapped;
      _bird.Hit += OnHit;
    }

    private void Start()
    {
      _manager = GameManager.Instance;
      if (_manager != null)
      {
        _manager.EpisodeStarted += OnEpisodeStarted;
      }
    }

    /// <summary>Każdy epizod zaczyna się w gnieździe: poza siedząca, potem płynny wylot.</summary>
    private void OnEpisodeStarted()
    {
      _perch = 1f;
      _tilt = 0f;
    }

    private void OnDestroy()
    {
      if (_manager != null)
      {
        _manager.EpisodeStarted -= OnEpisodeStarted;
      }

      if (_bird != null)
      {
        _bird.Flapped -= OnFlapped;
        _bird.Hit -= OnHit;
      }
    }

    private void OnFlapped()
    {
      _squash = 1f;
      _wingBoost = 1f;
    }

    private void OnHit()
    {
      _hitShake = 1f;
    }

    private void LateUpdate()
    {
      if (_visual == null)
      {
        return;
      }

      var dt = Time.deltaTime;
      var manager = GameManager.Instance;
      var state = manager != null ? manager.State : GameState.Ready;

      // Pochylenie dziobem w górę / w dół.
      float targetTilt;
      if (state == GameState.Ready)
      {
        targetTilt = 0f;
      }
      else if (!_bird.IsAlive)
      {
        targetTilt = 0f; // ragdoll: obrót wynika z fizyki (obiekt główny ptaka się toczy)
      }
      else
      {
        targetTilt = Mathf.Clamp(_bird.VerticalVelocity * 6f, maxTiltDown, maxTiltUp);
      }

      var speed = _bird.IsAlive ? tiltSpeed : tiltSpeed * 0.6f;
      _tilt = Mathf.Lerp(_tilt, targetTilt, 1f - Mathf.Exp(-speed * dt));

      // Siedzenie w gnieździe -> lot (płynne przejście w ~0.3 s po starcie).
      _perch = (manager != null ? manager.IsPerched : state == GameState.Ready)
        ? Mathf.MoveTowards(_perch, 1f, dt * 2.5f)
        : Mathf.MoveTowards(_perch, 0f, dt * 3.5f);

      var perch = _perch * _perch * (3f - (2f * _perch)); // smoothstep

      // W gnieździe ptak rozgląda się i lekko "oddycha"; po trafieniu krótkie otrząśnięcie.
      _hitShake = Mathf.MoveTowards(_hitShake, 0f, dt * 3f);
      var look = Mathf.Sin(Time.time * 0.9f) * 25f * perch;
      var breathe = Mathf.Sin(Time.time * 2.5f) * 0.012f * perch;
      _visual.localPosition = new Vector3(0f, breathe, 0f);
      var wobble = Mathf.Sin(Time.time * 45f) * 18f * _hitShake;
      _visual.localRotation = Quaternion.Euler(wobble, 0f, _tilt)
                              * Quaternion.Euler(0f, facingYaw + look, 0f)
                              * Quaternion.Euler(_modelPitch * (1f - perch), 0f, 0f);

      // Squash & stretch po skoku.
      _squash = Mathf.MoveTowards(_squash, 0f, dt * 5f);
      var s = Mathf.Sin(_squash * Mathf.PI) * 0.18f;

      // Efekty znajdziek: "Mały ptak" (skala i kolider), "Tarcza" (bańka), "Widmo" (migotanie).
      var effects = manager != null && manager.Spawner != null ? manager.Spawner.Effects : null;
      var mini = effects != null && effects.Mini && state == GameState.Playing;
      _size = Mathf.MoveTowards(_size, mini ? 0.62f : 1f, dt * 2.2f);
      _bird.SetSizeScale(_size);
      _visual.localScale = new Vector3(1f + s, 1f - s, 1f + s) * _size;
      UpdateBubble(effects != null && effects.Shield && state == GameState.Playing, effects != null ? effects.Remaining(PickupKind.Shield) : 0f);

      // Miganie w czasie nietykalności po utracie HP; płynne migotanie przy "Widmie".
      var ghost = effects != null && effects.Ghost && state == GameState.Playing;
      var visible = !_bird.IsAlive || manager == null
        || ((!manager.IsInvulnerable || Mathf.Repeat(Time.time * 12f, 1f) < 0.6f)
            && (!ghost || Mathf.Repeat(Time.time * 5f, 1f) < 0.72f));
      foreach (var r in _renderers)
      {
        if (r != null)
        {
          r.enabled = visible;
        }
      }

      AnimateWings(dt, state, perch);
    }

    /// <summary>Przezroczysta bańka wokół ptaka, gdy aktywna jest tarcza (miga, gdy zostaje mało czasu).</summary>
    private void UpdateBubble(bool active, float remaining)
    {
      if (active && _bubble == null)
      {
        _bubbleMaterial = ArtLibrary.Unlit(new Color(0.3f, 0.85f, 1f, 0.3f));
        var go = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "ShieldBubble", transform, _bubbleMaterial);
        _bubble = go.transform;
      }

      if (_bubble == null)
      {
        return;
      }

      var show = active && (remaining > 3f || Mathf.Repeat(Time.time * 6f, 1f) < 0.65f);
      _bubble.gameObject.SetActive(show);
      if (show)
      {
        _bubble.localScale = Vector3.one * (1.25f * _size) * (1f + (Mathf.Sin(Time.time * 6f) * 0.04f));
        _bubbleMaterial.SetColor("_BaseColor", new Color(0.3f, 0.85f, 1f, 0.26f + (Mathf.Sin(Time.time * 4f) * 0.06f)));
      }
    }

    private void OnDisable()
    {
      if (_bubbleMaterial != null)
      {
        Destroy(_bubbleMaterial);
      }
    }

    /// <summary>Obrót, który kładzie płaskie skrzydło pionowo na boku ptaka (rozpiętość do tyłu).</summary>
    private static Quaternion FoldedRotation(float side)
    {
      var span = new Vector3(0f, -0.35f, -1f).normalized;
      var x = side > 0f ? span : -span;
      var z = new Vector3(0f, 1f, -0.35f).normalized; // krawędź natarcia u góry
      var y = Vector3.Cross(z, x);
      return Quaternion.LookRotation(z, y);
    }

    private void AnimateWings(float dt, GameState state, float perch)
    {
      if (_wings.Length == 0)
      {
        return;
      }

      _wingBoost = Mathf.MoveTowards(_wingBoost, 0f, dt * 2.5f);

      float shoulder;
      float elbow;
      float twist;
      if (!_bird.IsAlive)
      {
        // Po śmierci skrzydła bezwładnie unoszą się do góry.
        shoulder = 55f;
        elbow = 25f;
        twist = 0f;
      }
      else
      {
        var rate = 9f + (_wingBoost * 14f);
        var amplitude = 26f + (_wingBoost * 24f);
        _wingPhase += dt * rate;

        // Ramię prowadzi, lotki podążają z opóźnieniem fazy (płynny ruch "fali").
        // Skrzydła wokół pozycji ~22° w górę; w dół nie schodzą poniżej -12°, żeby nie wchodziły w tułów.
        shoulder = Mathf.Max(-12f, 22f + (Mathf.Sin(_wingPhase) * amplitude));
        elbow = Mathf.Sin(_wingPhase - 0.9f) * amplitude * 0.65f;
        twist = Mathf.Cos(_wingPhase) * 12f;

        // Przy szybkim opadaniu skrzydła lekko się składają.
        if (_bird.VerticalVelocity < -4f && _wingBoost < 0.1f)
        {
          shoulder = Mathf.Lerp(shoulder, 35f, 0.5f);
        }
      }

      foreach (var wing in _wings)
      {
        // Dodatni kąt wokół osi Z unosi prawe skrzydło (+X), dla lewego odwracamy znak.
        var flyRoot = Quaternion.Euler(twist, 0f, wing.Side * shoulder);
        var flyOuter = Quaternion.Euler(0f, 0f, wing.Side * elbow);

        // Złożone: skrzydło pionowo przy boku tułowia, końcówką do tyłu i lekko w dół.
        var foldRoot = FoldedRotation(wing.Side);
        var foldOuter = Quaternion.Euler(0f, wing.Side * 20f, 0f);
        var foldPosition = new Vector3(wing.Side * 0.14f, -0.17f, -0.04f);

        wing.Root.localPosition = Vector3.Lerp(wing.Shoulder, foldPosition, perch);
        wing.Root.localRotation = Quaternion.Slerp(flyRoot, foldRoot, perch);
        wing.Outer.localRotation = Quaternion.Slerp(flyOuter, foldOuter, perch);
      }
    }
  }
}
