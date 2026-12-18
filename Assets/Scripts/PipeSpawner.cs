using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Generuje pary rur 3D z kolizjami 2D oraz znajdźki pomiędzy nimi.
  /// Bazowo rury są nieruchome, mają stałą szerokość szczeliny i stały odstęp —
  /// zmienne warunki z raportu włączają dopiero zebrane znajdźki (ActiveEffects).
  /// </summary>
  public sealed class PipeSpawner : MonoBehaviour
  {
    [Header("Rury")]
    [SerializeField] private float baseGap = 2.35f;
    [SerializeField] private float gapJitter = 0.15f;
    [SerializeField] private float gapMinY = -1.0f;
    [SerializeField] private float gapMaxY = 1.4f;
    [SerializeField] private float spacing = 4.2f;
    [SerializeField] private float pipeWidth = 1.24f;
    [SerializeField] private float capWidthFactor = 1.25f;
    [SerializeField] private float capHeight = 0.5f;
    [SerializeField] private float pipeTopLimit = 12f;

    [Header("Efekt: losowe przeszkody")]
    [SerializeField] private float randomSpacingMin = 3.3f;
    [SerializeField] private float randomSpacingMax = 5.6f;
    [SerializeField] private float randomGapMinY = -1.9f;
    [SerializeField] private float randomGapMaxY = 2.3f;

    [Header("Efekt: ruchome rury")]
    [SerializeField] private float moveAmplitudeMin = 0.45f;
    [SerializeField] private float moveAmplitudeMax = 0.85f;
    [SerializeField] private float moveFrequencyMin = 0.35f;
    [SerializeField] private float moveFrequencyMax = 0.7f;

    [Header("Znajdźki")]
    [Tooltip("Minimalna i maksymalna liczba par rur między kolejnymi znajdźkami.")]
    [SerializeField] private int pickupEveryMin = 5;
    [SerializeField] private int pickupEveryMax = 9;
    [SerializeField] private float pickupMinY = -1.8f;
    [SerializeField] private float pickupMaxY = 2.6f;

    private static readonly Color[] PipeColors =
    {
      new(0.36f, 0.78f, 0.27f),
      new(0.3f, 0.72f, 0.42f),
      new(0.45f, 0.8f, 0.22f),
    };

    private static readonly Color[] AutumnPipeColors =
    {
      new(0.62f, 0.4f, 0.26f),
      new(0.55f, 0.36f, 0.3f),
      new(0.68f, 0.5f, 0.24f),
    };

    private static readonly Color[] WinterPipeColors =
    {
      new(0.5f, 0.72f, 0.88f),
      new(0.58f, 0.78f, 0.9f),
    };

    private static readonly Color MovingPipeColor = new(0.95f, 0.55f, 0.2f);

    // Wagi losowania znajdziek (indeks = PickupKind).
    private static readonly float[] PickupWeights = { 11f, 11f, 9f, 11f, 9f, 8f, 12f, 9f, 8f, 6f, 7f, 4f };

    private readonly ActiveEffects _effects = new();
    private float _distanceToNext;
    private int _pairIndex;
    private int _pairsUntilPickup;
    private Transform _bird;
    private Transform _pipesRoot;

    public ActiveEffects Effects => _effects;

    /// <summary>
    /// Po śmierci ptaka rury stają się lite (nie trigger), żeby ragdoll się od nich odbijał,
    /// zamiast przenikać. Wracają do triggerów przy nowych parach (ResetSpawner je kasuje).
    /// </summary>
    public void SetPipesSolid(bool solid)
    {
      if (_pipesRoot == null)
      {
        return;
      }

      foreach (var collider in _pipesRoot.GetComponentsInChildren<Collider2D>())
      {
        if (collider.GetComponentInParent<Hazard>() != null && collider.GetComponent<Pickup>() == null)
        {
          collider.isTrigger = !solid;
        }
      }
    }

    /// <summary>Gdy true, nowe pary rur się nie pojawiają (zapowiedziany pitstop).</summary>
    public bool HoldSpawning { get; set; }

    /// <summary>Po pitstopie: pierwsza nowa para pojawi się po przebyciu podanego dystansu.</summary>
    public void RestartAfterPitstop(float distance) => _distanceToNext = distance;

    /// <summary>Czy przed ptakiem (lub tuż za nim) jest jeszcze jakaś para rur albo znajdźka.</summary>
    public bool AnyPipeOrPickupAhead(float birdX)
    {
      foreach (var pair in Pairs())
      {
        if (pair.transform.position.x > birdX - pair.HalfWidth - 0.3f)
        {
          return true;
        }

        var pickup = pair.GetComponentInChildren<Pickup>();
        if (pickup != null && !pickup.IsCollected && pickup.transform.position.x > birdX - 0.5f)
        {
          return true;
        }
      }

      return false;
    }

    public void Initialize(Transform bird)
    {
      _bird = bird;
      _pipesRoot = new GameObject("Pipes").transform;
      _pipesRoot.SetParent(transform, false);
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      if (manager == null || !manager.IsPlaying)
      {
        return;
      }

      _effects.Tick(Time.deltaTime);

      // Zmienna prędkość rozgrywki (płynne przejście do wartości docelowej).
      GameWorld.SpeedMultiplier = Mathf.MoveTowards(
        GameWorld.SpeedMultiplier,
        _effects.TargetSpeedMultiplier,
        Time.deltaTime * 0.8f);

      // Rury pojawiają się co określony dystans (poprawne odstępy przy zmiennej prędkości).
      if (HoldSpawning)
      {
        return;
      }

      _distanceToNext -= GameWorld.ScrollSpeed * Time.deltaTime;
      if (_distanceToNext > 0f)
      {
        return;
      }

      var nextSpacing = _effects.RandomLayout ? Random.Range(randomSpacingMin, randomSpacingMax) : spacing;
      SpawnPair(nextSpacing);
      _pairIndex++;
      _distanceToNext += nextSpacing;
    }

    /// <summary>Usuwa rury i efekty, przywraca bazową prędkość. Pierwsza para pojawi się od razu.</summary>
    public void ResetSpawner()
    {
      ClearPipes();
      _effects.Clear();
      HoldSpawning = false;
      _distanceToNext = 0f;
      _pairIndex = 0;
      _pairsUntilPickup = Random.Range(pickupEveryMin - 2, pickupEveryMax - 3); // pierwsza znajdźka dość wcześnie
      GameWorld.SpeedMultiplier = 1f;
    }

    public void ClearPipes()
    {
      if (_pipesRoot == null)
      {
        return;
      }

      for (var i = _pipesRoot.childCount - 1; i >= 0; i--)
      {
        Destroy(_pipesRoot.GetChild(i).gameObject);
      }
    }

    /// <summary>
    /// Aktywuje efekt znajdźki. Zmiany szczelin i ruchu dotyczą od razu rur przed ptakiem
    /// (z zapasem, żeby nie zmieniać rury, w której ptak właśnie jest), a także nowych rur.
    /// </summary>
    public void ApplyPickup(PickupKind kind)
    {
      _effects.Activate(kind);
      var birdX = _bird != null ? _bird.position.x : GameWorld.BirdX;

      foreach (var pair in Pairs())
      {
        if (pair.transform.position.x < birdX + 1.6f)
        {
          continue;
        }

        if (kind == PickupKind.WideGap)
        {
          pair.SetGapBonus(ActiveEffects.WideGapBonus);
        }
        else if (kind == PickupKind.MovingPipes)
        {
          pair.SetMotion(
            Random.Range(moveAmplitudeMin, moveAmplitudeMax),
            Random.Range(moveFrequencyMin, moveFrequencyMax),
            MovingPipeColor);
        }
      }
    }

    /// <summary>Najbliższa para rur przed ptakiem (obserwacja dla agenta RL).</summary>
    public PipePair GetNearestPipeAhead(float birdX)
    {
      PipePair nearest = null;
      var bestDistance = float.MaxValue;
      foreach (var pair in Pairs())
      {
        // Para jest "przed" ptakiem, dopóki jej prawa krawędź go nie minęła.
        var distance = pair.transform.position.x - birdX;
        if (distance < -pair.HalfWidth || distance >= bestDistance)
        {
          continue;
        }

        bestDistance = distance;
        nearest = pair;
      }

      return nearest;
    }

    /// <summary>Najbliższa niezebrana znajdźka przed ptakiem (obserwacja dla agenta RL).</summary>
    public Pickup GetNearestPickupAhead(float birdX)
    {
      Pickup nearest = null;
      var bestDistance = float.MaxValue;
      foreach (var pair in Pairs())
      {
        var pickup = pair.GetComponentInChildren<Pickup>();
        if (pickup == null || pickup.IsCollected)
        {
          continue;
        }

        var distance = pickup.transform.position.x - birdX;
        if (distance < -0.5f || distance >= bestDistance)
        {
          continue;
        }

        bestDistance = distance;
        nearest = pickup;
      }

      return nearest;
    }

    private System.Collections.Generic.IEnumerable<PipePair> Pairs()
    {
      if (_pipesRoot == null)
      {
        yield break;
      }

      for (var i = 0; i < _pipesRoot.childCount; i++)
      {
        var pair = _pipesRoot.GetChild(i).GetComponent<PipePair>();
        if (pair != null)
        {
          yield return pair;
        }
      }
    }

    /// <summary>
    /// Wybiera typ słupa: im dalej w grze, tym więcej odblokowanych rodzajów
    /// i większa szansa na słup inny niż klasyczny.
    /// </summary>
    private PipeType RollType()
    {
      var specialChance = Mathf.Clamp(0.12f + (_pairIndex * 0.035f), 0f, 0.7f);
      if (_pairIndex < PipeInfo.UnlockPair(PipeType.Narrow) || Random.value > specialChance)
      {
        return PipeType.Classic;
      }

      var available = new System.Collections.Generic.List<PipeType>();
      for (var i = 1; i < PipeInfo.TypeCount; i++)
      {
        if (_pairIndex >= PipeInfo.UnlockPair((PipeType)i))
        {
          available.Add((PipeType)i);
        }
      }

      return available[Random.Range(0, available.Count)];
    }

    /// <summary>Czerwone (wąskie) i złote (śmigło) słupy są dodatkowo szersze, bo ich szczeliny są trudniejsze.</summary>
    private static float WidthFactor(PipeType type) => type switch
    {
      PipeType.Narrow => 1.2f,
      PipeType.Rotor => 1.12f,
      PipeType.Pulsing => 1.06f,
      PipeType.Double => 1.08f,
      _ => 1f,
    };

    private static Season CurrentSeason() => SeasonController.Instance != null ? SeasonController.Instance.Current : Season.Summer;

    private void SpawnPair(float nextSpacing)
    {
      var type = RollType();
      var gap = type switch
      {
        PipeType.Narrow => 1.7f + Random.Range(-0.08f, 0.08f),
        PipeType.Pulsing => 2.5f,
        PipeType.Double => 4.3f,
        PipeType.Rotor => 4f,
        _ => baseGap + Random.Range(-gapJitter, gapJitter),
      };

      gap *= SeasonEffects.GapScale(CurrentSeason());

      var minCenter = GameWorld.GroundTopY + (gap * 0.5f) + 0.6f + (type == PipeType.Pulsing ? 0.3f : 0f);
      var maxCenter = GameWorld.CeilingBottomY - (gap * 0.5f) - 0.4f - (type == PipeType.Pulsing ? 0.3f : 0f);
      var rangeLow = _effects.RandomLayout ? randomGapMinY : gapMinY;
      var rangeHigh = _effects.RandomLayout ? randomGapMaxY : gapMaxY;
      var low = Mathf.Max(rangeLow, minCenter);
      var high = Mathf.Min(rangeHigh, maxCenter);
      var gapCenterY = low <= high ? Random.Range(low, high) : (minCenter + maxCenter) * 0.5f;
      var gapBottom = gapCenterY - (gap * 0.5f);
      var gapTop = gapCenterY + (gap * 0.5f);

      var pairObject = new GameObject($"PipePair_{type}");
      pairObject.transform.SetParent(_pipesRoot, false);
      pairObject.transform.position = new Vector3(GameWorld.PipeSpawnX, 0f, 0f);

      // Część ruchoma: kinematyczne ciało 2D, żeby przesuwane kolidery działały poprawnie.
      var moving = new GameObject("Moving");
      moving.transform.SetParent(pairObject.transform, false);
      moving.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;

      var width = pipeWidth * WidthFactor(type);
      var color = type == PipeType.Classic ? ClassicColor() : PipeInfo.Color(type);
      var bottom = CreatePipe(moving.transform, "BottomPipe", gapBottom, GameWorld.GroundTopY - 2f, false, color, width);
      var top = CreatePipe(moving.transform, "TopPipe", gapTop, pipeTopLimit, true, color, width);

      Transform rotorHub = null;
      if (type == PipeType.Double)
      {
        // Pływający blok pośrodku dzieli szczelinę na dwie węższe.
        const float half = 0.55f;
        CreatePipe(moving.transform, "BlockBottomHalf", gapCenterY - half, gapCenterY, true, color, width);
        CreatePipe(moving.transform, "BlockTopHalf", gapCenterY + half, gapCenterY, false, color, width);
      }
      else if (type == PipeType.Rotor)
      {
        rotorHub = CreateRotorBar(moving.transform, gapCenterY, color);
      }

      var pair = pairObject.AddComponent<PipePair>();
      pair.Rotor = rotorHub;
      pair.Configure(type, gapCenterY, gap, _bird, moving.transform, top, bottom, width * capWidthFactor * 0.5f);

      if (type == PipeType.Pulsing)
      {
        pair.SetPulse(0.55f, 0.4f);
      }

      if (_effects.WideGap)
      {
        pair.SetGapBonus(ActiveEffects.WideGapBonus, true);
      }

      if (type == PipeType.Moving || _effects.MovingPipes)
      {
        pair.SetMotion(
          Random.Range(moveAmplitudeMin, moveAmplitudeMax),
          Random.Range(moveFrequencyMin, moveFrequencyMax),
          MovingPipeColor);
      }

      // Znajdźki są rzadkie: co kilka par, w połowie drogi do następnej (pomiędzy słupkami).
      _pairsUntilPickup--;
      if (_pairsUntilPickup <= 0)
      {
        _pairsUntilPickup = Mathf.Max(2, Mathf.RoundToInt(Random.Range(pickupEveryMin, pickupEveryMax + 1) * SeasonEffects.PickupIntervalScale(CurrentSeason())));
        var y = Random.Range(pickupMinY, pickupMaxY);
        Pickup.Create(RollPickup(), pairObject.transform, new Vector3(nextSpacing * 0.5f, y, 0f));
      }
    }

    /// <summary>Obracająca się belka pośrodku szczeliny (dodatkowa przeszkoda).</summary>
    private Transform CreateRotorBar(Transform parent, float centerY, Color color)
    {
      const float length = 1.05f;
      const float thickness = 0.17f;

      var hub = new GameObject("Rotor");
      hub.transform.SetParent(parent, false);
      hub.transform.localPosition = new Vector3(0f, centerY, 0f);
      hub.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
      hub.AddComponent<Hazard>().Kind = HazardKind.Pipe;

      var collider = hub.AddComponent<BoxCollider2D>();
      collider.size = new Vector2(length, thickness);
      collider.isTrigger = true;

      var direction = Random.value < 0.5f ? 1f : -1f;
      hub.AddComponent<Spinner>().Configure(new Vector3(0f, 0f, direction * Random.Range(28f, 42f)), true);

      var material = ArtLibrary.StylizedFixed(color, null, 0.4f);
      var bar = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Bar", hub.transform, material);
      bar.transform.localScale = new Vector3(length, thickness, thickness * 1.6f);
      for (var side = -1; side <= 1; side += 2)
      {
        var end = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "End", hub.transform, ArtLibrary.StylizedFixed(color * 0.7f, null, 0.4f));
        end.transform.localPosition = new Vector3(side * length * 0.5f, 0f, 0f);
        end.transform.localScale = Vector3.one * (thickness * 1.9f);
      }

      var center = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Hub", hub.transform, ArtLibrary.StylizedFixed(Color.white * 0.9f, null, 0.5f));
      center.transform.localScale = Vector3.one * 0.32f;
      return hub.transform;
    }

    /// <summary>Klasyczne słupy zmieniają barwę z porą roku (jesienią brąz zamiast zieleni, zimą lód).</summary>
    private static Color ClassicColor()
    {
      var seasons = SeasonController.Instance;
      var season = seasons != null ? seasons.Current : Season.Summer;
      var palette = season switch
      {
        Season.Autumn => AutumnPipeColors,
        Season.Winter => WinterPipeColors,
        _ => PipeColors,
      };

      return palette[Random.Range(0, palette.Length)];
    }

    private PickupKind RollPickup()
    {
      var manager = GameManager.Instance;
      var fullHealth = manager == null || manager.Health >= GameManager.MaxHealth;

      var total = 0f;
      for (var i = 0; i < PickupWeights.Length; i++)
      {
        total += (fullHealth && i == (int)PickupKind.Heart) ? 0f : PickupWeights[i];
      }

      var roll = Random.value * total;
      for (var i = 0; i < PickupWeights.Length; i++)
      {
        var w = (fullHealth && i == (int)PickupKind.Heart) ? 0f : PickupWeights[i];
        if (roll < w)
        {
          return (PickupKind)i;
        }

        roll -= w;
      }

      return PickupKind.WideGap;
    }

    /// <param name="gapEdgeY">Krawędź szczeliny (koniec rury z kołnierzem).</param>
    /// <param name="farEdgeY">Drugi koniec rury (w ziemi lub poza kadrem u góry).</param>
    private Transform CreatePipe(Transform parent, string name, float gapEdgeY, float farEdgeY, bool top, Color color, float pipeWidth)
    {
      var pipe = new GameObject(name);
      pipe.transform.SetParent(parent, false);
      pipe.AddComponent<Hazard>().Kind = HazardKind.Pipe;

      var dir = top ? 1f : -1f; // kierunek od szczeliny w głąb rury
      var length = Mathf.Abs(farEdgeY - gapEdgeY);
      var capWidth = pipeWidth * capWidthFactor;

      // Kolizje 2D: korpus + szerszy kołnierz.
      var body2D = pipe.AddComponent<BoxCollider2D>();
      body2D.size = new Vector2(pipeWidth * 0.94f, length);
      body2D.offset = new Vector2(0f, gapEdgeY + (dir * length * 0.5f));
      body2D.isTrigger = true; // ptak przelatuje przez rurę, tracąc 1 HP

      var cap2D = pipe.AddComponent<BoxCollider2D>();
      cap2D.size = new Vector2(capWidth * 0.94f, capHeight);
      cap2D.offset = new Vector2(0f, gapEdgeY + (dir * capHeight * 0.5f));
      cap2D.isTrigger = true;

      // Wygląd 3D: walec (korpus).
      var bodyMaterial = ArtLibrary.StylizedFixed(color, null, 0.35f);
      var body = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Body", pipe.transform, bodyMaterial);
      var bodyStart = gapEdgeY + (dir * capHeight * 0.4f);
      var bodyLength = Mathf.Abs(farEdgeY - bodyStart);
      body.transform.localPosition = new Vector3(0f, bodyStart + (dir * bodyLength * 0.5f), 0f);
      body.transform.localScale = new Vector3(pipeWidth, bodyLength * 0.5f, pipeWidth);

      // Kołnierz: model "pipe" (krótki, pusty w środku segment) albo szerszy walec.
      var capColor = Color.Lerp(color, Color.white, 0.18f);
      var capMaterial = ArtLibrary.StylizedFixed(capColor, null, 0.4f);
      var capBottomY = top ? gapEdgeY : gapEdgeY - capHeight;
      var cap = MeshLibrary.Spawn(
        "pipe",
        pipe.transform,
        new Vector3(0f, capBottomY, 0f),
        new Vector3(capWidth, capHeight / 0.564f, capWidth),
        0f,
        (_, _) => capMaterial);

      if (cap == null)
      {
        var fallback = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Cap", pipe.transform, capMaterial);
        fallback.transform.localPosition = new Vector3(0f, capBottomY + (capHeight * 0.5f), 0f);
        fallback.transform.localScale = new Vector3(capWidth, capHeight * 0.5f, capWidth);
      }

      // Ciemny "otwór" wewnątrz kołnierza.
      var hole = ArtLibrary.CreatePrimitive(
        PrimitiveType.Cylinder,
        "Hole",
        pipe.transform,
        ArtLibrary.StylizedFixed(color * 0.35f, null, 0f));
      hole.transform.localPosition = new Vector3(0f, gapEdgeY + (dir * 0.06f), 0f);
      hole.transform.localScale = new Vector3(capWidth * 0.62f, 0.02f, capWidth * 0.62f);
      return pipe.transform;
    }
  }
}
