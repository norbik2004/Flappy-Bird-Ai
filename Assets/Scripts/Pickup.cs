using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Znajdźka unosząca się między słupkami. Po dotknięciu przez ptaka aktywuje efekt
  /// (patrz PickupKind / ActiveEffects). Porusza się razem z parą rur, do której należy.
  /// </summary>
  public sealed class Pickup : MonoBehaviour
  {
    private Transform _visual;
    private Transform _halo;
    private Material _haloMaterial;
    private Material _sparkMaterial;
    private Color _haloColor;
    private Transform[] _sparks = System.Array.Empty<Transform>();
    private Collider2D _collider;
    private float _phase;
    private float _age;
    private float _collectTime = -1f;
    private bool _collected;
    private bool _flat;

    public PickupKind Kind { get; private set; }
    public bool IsCollected => _collected;

    public static Pickup Create(PickupKind kind, Transform parent, Vector3 localPosition)
    {
      var go = new GameObject($"Pickup_{kind}");
      go.transform.SetParent(parent, false);
      go.transform.localPosition = localPosition;

      var trigger = go.AddComponent<CircleCollider2D>();
      trigger.isTrigger = true;
      trigger.radius = 0.5f;

      var pickup = go.AddComponent<Pickup>();
      pickup.Kind = kind;
      pickup._collider = trigger;
      pickup._phase = Random.Range(0f, 10f);
      pickup.BuildVisual();
      return pickup;
    }

    /// <summary>Zebranie: błysk cząsteczek i animacja "wessania" (powiększenie, obrót, zanik).</summary>
    public void Collect()
    {
      if (_collected)
      {
        return;
      }

      _collected = true;
      _collectTime = 0f;
      _collider.enabled = false;
      var color = PickupInfo.Color(Kind);
      FxBurst.Spawn(transform.position, 14, color, PrimitiveType.Sphere, 0.12f, 4f, 0.7f, 1f, Vector3.zero);
      FxBurst.Spawn(transform.position, 6, Color.white, PrimitiveType.Cube, 0.08f, 2.5f, 0.5f, 3f, Vector3.up);
    }

    private void Update()
    {
      if (_visual == null)
      {
        return;
      }

      var dt = Time.deltaTime;
      var playing = GameManager.Instance != null && GameManager.Instance.IsWorldMoving;
      if (playing || _collected)
      {
        _phase += dt;
      }

      _age += dt;

      if (_collected)
      {
        _collectTime += dt;
        var t = Mathf.Clamp01(_collectTime / 0.35f);
        var pop = 1f + (Mathf.Sin(t * Mathf.PI) * 0.6f);
        transform.localScale = Vector3.one * (pop * (1f - (t * t)));
        _visual.localRotation = Quaternion.Euler(0f, _phase * 720f, 0f);
        _visual.localPosition += Vector3.up * (dt * 2.5f);
        if (t >= 1f)
        {
          Destroy(gameObject);
        }

        return;
      }

      // Pojawienie się: sprężysty "pop" od zera (z lekkim przeskokiem).
      var appear = Mathf.Clamp01(_age / 0.45f);
      var overshoot = 1f + (Mathf.Sin(appear * Mathf.PI) * 0.25f);
      transform.localScale = Vector3.one * (appear * overshoot);

      // Unoszenie się (bobbing) z lekkim kołysaniem na boki.
      var bob = Mathf.Sin(_phase * 2.6f) * 0.14f;
      _visual.localPosition = new Vector3(Mathf.Sin(_phase * 1.3f) * 0.04f, bob, 0f);

      // Płaskie znajdźki kołyszą się (zawsze widać awers); bryłowe kręcą się wolno.
      var yaw = _flat ? Mathf.Sin(_phase * 1.8f) * 38f : _phase * 70f;
      var roll = Mathf.Sin(_phase * 2.2f) * 7f;
      _visual.localRotation = Quaternion.Euler(10f, yaw, roll);

      // Pulsująca poświata zwrócona do kamery.
      if (_halo != null)
      {
        var camera = Camera.main;
        if (camera != null)
        {
          _halo.rotation = camera.transform.rotation;
        }

        var pulse = 0.9f + (Mathf.Sin(_phase * 4f) * 0.12f);
        _halo.localScale = Vector3.one * (1.7f * pulse);
        _haloMaterial.SetColor("_BaseColor", new Color(_haloColor.r, _haloColor.g, _haloColor.b, 0.42f + (Mathf.Sin(_phase * 4f) * 0.12f)));
      }

      // Iskierki krążące wokół znajdźki.
      for (var i = 0; i < _sparks.Length; i++)
      {
        var angle = (_phase * 2.2f) + (i * Mathf.PI * 2f / _sparks.Length);
        var radius = 0.58f + (Mathf.Sin((_phase * 3f) + i) * 0.05f);
        _sparks[i].localPosition = new Vector3(Mathf.Cos(angle) * radius, (Mathf.Sin(angle) * radius * 0.45f) + bob, Mathf.Sin(angle) * 0.1f);
        _sparks[i].localScale = Vector3.one * (0.07f + (0.03f * Mathf.Sin((_phase * 6f) + (i * 2f))));
      }
    }

    private void BuildVisual()
    {
      _visual = new GameObject("Visual").transform;
      _visual.SetParent(transform, false);

      var color = PickupInfo.Color(Kind);
      var main = ArtLibrary.StylizedFixed(color, null, 0.6f);
      var white = ArtLibrary.StylizedFixed(Color.white, null, 0.3f);
      var dark = ArtLibrary.StylizedFixed(color * 0.55f, null, 0.4f);

      switch (Kind)
      {
        case PickupKind.WideGap:
          // Dwie płytki rozsunięte w pionie — "szersza szczelina".
          Part(PrimitiveType.Cube, main, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.13f, 0.5f));
          Part(PrimitiveType.Cube, main, new Vector3(0f, -0.2f, 0f), new Vector3(0.5f, 0.13f, 0.5f));
          Part(PrimitiveType.Sphere, white, Vector3.zero, Vector3.one * 0.14f);
          break;

        case PickupKind.MovingPipes:
          // Miniaturowa rura.
          Part(PrimitiveType.Cylinder, main, new Vector3(0f, -0.06f, 0f), new Vector3(0.3f, 0.2f, 0.3f));
          Part(PrimitiveType.Cylinder, dark, new Vector3(0f, 0.17f, 0f), new Vector3(0.4f, 0.07f, 0.4f));
          break;

        case PickupKind.SpeedUp:
          // Rakieta: kapsuła z białym nosem.
          Part(PrimitiveType.Capsule, main, Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), new Vector3(0f, 0f, 90f));
          Part(PrimitiveType.Sphere, white, new Vector3(0.25f, 0f, 0f), Vector3.one * 0.18f);
          Part(PrimitiveType.Cube, dark, new Vector3(-0.24f, 0f, 0f), new Vector3(0.12f, 0.36f, 0.06f));
          break;

        case PickupKind.SlowDown:
          // Zegar: niebieska tarcza z białymi wskazówkami.
          Part(PrimitiveType.Cylinder, main, Vector3.zero, new Vector3(0.55f, 0.05f, 0.55f), new Vector3(90f, 0f, 0f));
          Part(PrimitiveType.Cube, white, new Vector3(0f, 0.08f, -0.06f), new Vector3(0.05f, 0.2f, 0.03f));
          Part(PrimitiveType.Cube, white, new Vector3(0.06f, 0f, -0.06f), new Vector3(0.15f, 0.05f, 0.03f));
          break;

        case PickupKind.RandomLayout:
          // Kostka do gry.
          Part(PrimitiveType.Cube, main, Vector3.zero, Vector3.one * 0.42f);
          Part(PrimitiveType.Sphere, white, new Vector3(0f, 0f, -0.21f), Vector3.one * 0.09f);
          Part(PrimitiveType.Sphere, white, new Vector3(0.21f, 0.1f, 0.1f), Vector3.one * 0.08f);
          Part(PrimitiveType.Sphere, white, new Vector3(0.21f, -0.1f, -0.1f), Vector3.one * 0.08f);
          Part(PrimitiveType.Sphere, white, new Vector3(-0.1f, 0.21f, -0.1f), Vector3.one * 0.08f);
          Part(PrimitiveType.Sphere, white, new Vector3(0.1f, 0.21f, 0.1f), Vector3.one * 0.08f);
          Part(PrimitiveType.Sphere, white, new Vector3(0f, 0.21f, 0f), Vector3.one * 0.08f);
          break;

        case PickupKind.Coin:
          // Gwiazdka: złota moneta z wypukłą "gwiazdą" z dwóch obróconych kwadratów.
          Part(PrimitiveType.Cylinder, main, Vector3.zero, new Vector3(0.62f, 0.05f, 0.62f), new Vector3(90f, 0f, 0f));
          Part(PrimitiveType.Cube, white, new Vector3(0f, 0f, -0.04f), new Vector3(0.26f, 0.26f, 0.04f), new Vector3(0f, 0f, 0f));
          Part(PrimitiveType.Cube, white, new Vector3(0f, 0f, -0.04f), new Vector3(0.26f, 0.26f, 0.04f), new Vector3(0f, 0f, 45f));
          break;

        case PickupKind.DoubleScore:
          // Tarcza z "x2": dwie skrzyżowane belki (x) i dwa słupki (2).
          Part(PrimitiveType.Cylinder, dark, Vector3.zero, new Vector3(0.66f, 0.05f, 0.66f), new Vector3(90f, 0f, 0f));
          Part(PrimitiveType.Cube, main, new Vector3(-0.14f, 0f, -0.05f), new Vector3(0.07f, 0.3f, 0.05f), new Vector3(0f, 0f, 40f));
          Part(PrimitiveType.Cube, main, new Vector3(-0.14f, 0f, -0.05f), new Vector3(0.07f, 0.3f, 0.05f), new Vector3(0f, 0f, -40f));
          Part(PrimitiveType.Cube, white, new Vector3(0.14f, 0.1f, -0.05f), new Vector3(0.2f, 0.06f, 0.05f), Vector3.zero);
          Part(PrimitiveType.Cube, white, new Vector3(0.14f, 0f, -0.05f), new Vector3(0.2f, 0.06f, 0.05f), Vector3.zero);
          Part(PrimitiveType.Cube, white, new Vector3(0.14f, -0.1f, -0.05f), new Vector3(0.2f, 0.06f, 0.05f), Vector3.zero);
          break;

        case PickupKind.Shield:
          // Tarcza: ciemna obręcz, jasna tarcza i biały środek.
          Part(PrimitiveType.Cylinder, dark, Vector3.zero, new Vector3(0.7f, 0.05f, 0.7f), new Vector3(90f, 0f, 0f));
          Part(PrimitiveType.Cylinder, main, new Vector3(0f, 0f, -0.03f), new Vector3(0.58f, 0.05f, 0.58f), new Vector3(90f, 0f, 0f));
          Part(PrimitiveType.Sphere, white, new Vector3(0f, 0f, -0.08f), new Vector3(0.22f, 0.22f, 0.12f));
          break;

        case PickupKind.Ghost:
          // Duszek: kapsuła z oczami i "falbanką" u dołu.
          Part(PrimitiveType.Capsule, white, new Vector3(0f, 0.04f, 0f), new Vector3(0.38f, 0.32f, 0.38f));
          Part(PrimitiveType.Sphere, dark, new Vector3(-0.07f, 0.1f, -0.17f), new Vector3(0.07f, 0.1f, 0.05f));
          Part(PrimitiveType.Sphere, dark, new Vector3(0.07f, 0.1f, -0.17f), new Vector3(0.07f, 0.1f, 0.05f));
          Part(PrimitiveType.Sphere, white, new Vector3(-0.12f, -0.2f, 0f), Vector3.one * 0.13f);
          Part(PrimitiveType.Sphere, white, new Vector3(0f, -0.22f, 0f), Vector3.one * 0.13f);
          Part(PrimitiveType.Sphere, white, new Vector3(0.12f, -0.2f, 0f), Vector3.one * 0.13f);
          break;

        case PickupKind.Mini:
          // Pisklę: mały ptaszek (ciało + głowa + dziób + oczy).
          Part(PrimitiveType.Sphere, main, new Vector3(0f, -0.04f, 0f), Vector3.one * 0.3f);
          Part(PrimitiveType.Sphere, main, new Vector3(0.1f, 0.14f, 0f), Vector3.one * 0.2f);
          Part(PrimitiveType.Cube, ArtLibrary.StylizedFixed(new Color(1f, 0.6f, 0.15f), null, 0.4f), new Vector3(0.22f, 0.13f, 0f), new Vector3(0.1f, 0.05f, 0.05f));
          Part(PrimitiveType.Sphere, dark, new Vector3(0.14f, 0.19f, -0.08f), Vector3.one * 0.04f);
          Part(PrimitiveType.Sphere, white, new Vector3(-0.08f, -0.04f, -0.12f), new Vector3(0.14f, 0.08f, 0.04f));
          break;

        case PickupKind.Diamond:
          // Diament: sześcian obrócony na wierzchołku + jasny środek.
          Part(PrimitiveType.Cube, main, Vector3.zero, Vector3.one * 0.34f, new Vector3(45f, 45f, 0f));
          Part(PrimitiveType.Cube, white, Vector3.zero, Vector3.one * 0.16f, new Vector3(45f, 45f, 0f));
          break;

        case PickupKind.Heart:
          // Serce: dwie kule + obrócony sześcian.
          Part(PrimitiveType.Sphere, main, new Vector3(-0.11f, 0.08f, 0f), Vector3.one * 0.3f);
          Part(PrimitiveType.Sphere, main, new Vector3(0.11f, 0.08f, 0f), Vector3.one * 0.3f);
          Part(PrimitiveType.Cube, main, new Vector3(0f, -0.07f, 0f), new Vector3(0.3f, 0.3f, 0.22f), new Vector3(0f, 0f, 45f));
          break;
      }

      // Poświata (billboard z miękkim kołem) + krążące iskierki.
      _haloColor = color;
      _haloMaterial = ArtLibrary.Unlit(new Color(color.r, color.g, color.b, 0.4f), ArtLibrary.RadialBlob());
      var halo = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "Halo", transform, _haloMaterial);
      halo.transform.localPosition = new Vector3(0f, 0f, 0.15f);
      _halo = halo.transform;

      _sparkMaterial = ArtLibrary.Unlit(Color.Lerp(color, Color.white, 0.6f));
      _sparks = new Transform[4];
      for (var i = 0; i < _sparks.Length; i++)
      {
        _sparks[i] = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Spark", transform, _sparkMaterial).transform;
      }

      _flat = Kind is PickupKind.WideGap or PickupKind.SlowDown or PickupKind.Coin or PickupKind.Heart or PickupKind.DoubleScore or PickupKind.Shield or PickupKind.Ghost or PickupKind.Mini;
    }

    private void Part(PrimitiveType type, Material material, Vector3 position, Vector3 scale, Vector3 euler = default)
    {
      var part = ArtLibrary.CreatePrimitive(type, type.ToString(), _visual, material);
      part.transform.localPosition = position;
      part.transform.localRotation = Quaternion.Euler(euler);
      part.transform.localScale = scale;
    }

    private void OnDestroy()
    {
      if (_haloMaterial != null)
      {
        Destroy(_haloMaterial);
      }

      if (_sparkMaterial != null)
      {
        Destroy(_sparkMaterial);
      }
    }
  }
}
