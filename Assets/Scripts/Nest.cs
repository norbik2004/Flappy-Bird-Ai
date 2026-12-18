using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Gniazdo na pniu drzewa, z którego ptak startuje. Na ekranie startowym stoi w miejscu,
  /// po starcie odpływa w lewo razem ze światem i znika za kadrem; przy nowym epizodzie wraca.
  /// </summary>
  public sealed class Nest : MonoBehaviour
  {
    private Vector3 _home;
    private bool _arriving;
    private GameObject _sign;

    public bool HasArrived => !_arriving && transform.position.x <= _home.x + 0.01f;
    public float DistanceToHome => Mathf.Max(0f, transform.position.x - _home.x);

    public static Nest Create()
    {
      var go = new GameObject("Nest");
      var nest = go.AddComponent<Nest>();
      nest._home = new Vector3(GameWorld.BirdX, GameWorld.BirdStartY - 0.42f, 0.05f);
      go.transform.position = nest._home;
      nest.Build();
      return nest;
    }

    /// <summary>Tabliczka "pitstop" (czerwony krzyż) widoczna przy gnieździe odpoczynku.</summary>
    public void SetPitstopSign(bool visible)
    {
      if (_sign != null)
      {
        _sign.SetActive(visible);
      }
    }

    public void ResetNest()
    {
      SetPitstopSign(false);
      _arriving = false;
      transform.position = _home;
      gameObject.SetActive(true);
    }

    /// <summary>Gniazdo wjeżdża z prawej strony i zatrzymuje się w miejscu startu ptaka.</summary>
    public void BeginArrival(float distance, bool pitstop)
    {
      SetPitstopSign(pitstop);
      _arriving = true;
      transform.position = _home + (Vector3.right * distance);
      gameObject.SetActive(true);
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      if (manager == null)
      {
        return;
      }

      if (manager.IsArriving && _arriving)
      {
        var p = transform.position;
        p.x = Mathf.Max(_home.x, p.x - (GameWorld.ScrollSpeed * Time.deltaTime));
        transform.position = p;
        if (p.x <= _home.x + 0.001f)
        {
          _arriving = false;
        }

        return;
      }

      if (!manager.IsPlaying)
      {
        return;
      }

      transform.position += Vector3.left * (GameWorld.ScrollSpeed * Time.deltaTime);
      if (transform.position.x < GameWorld.PipeDespawnX)
      {
        gameObject.SetActive(false);
      }
    }

    private void Build()
    {
      var bark = ArtLibrary.Stylized(new Color(0.42f, 0.28f, 0.17f), null, 0.2f);
      var barkDark = ArtLibrary.Stylized(new Color(0.33f, 0.21f, 0.13f), null, 0.2f);
      var straw = ArtLibrary.Stylized(new Color(0.62f, 0.46f, 0.26f), null, 0.3f);
      var strawLight = ArtLibrary.Stylized(new Color(0.76f, 0.6f, 0.36f), null, 0.3f);
      var inside = ArtLibrary.Stylized(new Color(0.24f, 0.16f, 0.09f), null, 0f);
      var leaves = new[]
      {
        ArtLibrary.Stylized(new Color(0.3f, 0.62f, 0.3f), null, 0.3f),
        ArtLibrary.Stylized(new Color(0.38f, 0.7f, 0.32f), null, 0.3f),
      };

      // Pień od ziemi do gniazda (+ odgałęzienie w bok).
      var trunkTop = -0.2f;
      var trunkBottom = GameWorld.GroundTopY - 0.3f - transform.position.y;
      var trunkLength = trunkTop - trunkBottom;
      Part(PrimitiveType.Cylinder, bark, new Vector3(0f, trunkBottom + (trunkLength * 0.5f), 0.25f), new Vector3(0.34f, trunkLength * 0.5f, 0.34f), Vector3.zero);
      Part(PrimitiveType.Cylinder, barkDark, new Vector3(0.38f, -0.55f, 0.35f), new Vector3(0.12f, 0.45f, 0.12f), new Vector3(0f, 0f, -50f));
      Part(PrimitiveType.Cylinder, barkDark, new Vector3(-0.32f, -1.1f, 0.35f), new Vector3(0.1f, 0.35f, 0.1f), new Vector3(0f, 0f, 55f));

      // Liście z tyłu i po bokach (nie zasłaniają ptaka).
      Part(PrimitiveType.Sphere, leaves[0], new Vector3(0.78f, -0.05f, 0.55f), new Vector3(0.6f, 0.45f, 0.5f), Vector3.zero);
      Part(PrimitiveType.Sphere, leaves[1], new Vector3(-0.62f, -0.75f, 0.55f), new Vector3(0.5f, 0.38f, 0.45f), Vector3.zero);

      // Misa gniazda + ciemne wnętrze.
      Part(PrimitiveType.Sphere, straw, new Vector3(0f, -0.05f, 0f), new Vector3(1.05f, 0.42f, 0.95f), Vector3.zero);
      Part(PrimitiveType.Cylinder, inside, new Vector3(0f, 0.12f, 0f), new Vector3(0.72f, 0.02f, 0.65f), Vector3.zero);

      // Splecione gałązki: dwa pierścienie stycznych patyczków z losowym przechyłem.
      var random = new System.Random(7);
      for (var layer = 0; layer < 2; layer++)
      {
        const int count = 18;
        var radius = layer == 0 ? 0.5f : 0.44f;
        var y = layer == 0 ? 0.04f : 0.14f;
        for (var i = 0; i < count; i++)
        {
          var angle = ((i + (layer * 0.5f)) / count) * Mathf.PI * 2f;
          var pos = new Vector3(Mathf.Cos(angle) * radius, y + (float)((random.NextDouble() - 0.5) * 0.06), Mathf.Sin(angle) * radius * 0.9f);
          var tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
          var tilt = (float)((random.NextDouble() - 0.5) * 40.0);
          var rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(90f, 0f, tilt);
          var twig = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Twig", transform, i % 3 == 0 ? strawLight : (i % 3 == 1 ? straw : barkDark));
          twig.transform.localPosition = pos;
          twig.transform.localRotation = rotation;
          twig.transform.localScale = new Vector3(0.07f, 0.26f, 0.07f);
        }
      }

      BuildSign(bark, barkDark);

      // Kilka wystających patyczków.
      for (var i = 0; i < 6; i++)
      {
        var angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
        var pos = new Vector3(Mathf.Cos(angle) * 0.52f, 0.02f, Mathf.Sin(angle) * 0.45f);
        var stick = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Stick", transform, strawLight);
        stick.transform.localPosition = pos;
        stick.transform.localRotation = Quaternion.LookRotation(new Vector3(pos.x, 0.4f, pos.z)) * Quaternion.Euler(90f, 0f, 0f);
        stick.transform.localScale = new Vector3(0.035f, 0.2f, 0.035f);
      }
    }

    /// <summary>
    /// Tabliczka z czerwonym krzyżem (pitstop) przybita do płotu w tle, za gniazdem.
    /// Płot stoi na Z = 4.6, tabliczka tuż przed nim; skala powiększona, bo jest daleko od kamery.
    /// </summary>
    private void BuildSign(Material post, Material dark)
    {
      _sign = new GameObject("PitstopSign");
      _sign.transform.SetParent(transform, false);
      var nestY = GameWorld.BirdStartY - 0.42f;
      _sign.transform.localPosition = new Vector3(2.3f, GameWorld.GroundTopY + 0.7f - nestY, 4.45f);
      _sign.transform.localScale = Vector3.one * 1.7f;

      var board = ArtLibrary.StylizedFixed(new Color(0.97f, 0.96f, 0.92f), null, 0.3f);
      var red = ArtLibrary.StylizedFixed(new Color(0.9f, 0.2f, 0.25f), null, 0.4f);

      var frame = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Frame", _sign.transform, dark);
      frame.transform.localScale = new Vector3(0.9f, 0.9f, 0.05f);
      frame.transform.localPosition = new Vector3(0f, 0f, 0.02f);
      var plate = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Plate", _sign.transform, board);
      plate.transform.localScale = new Vector3(0.8f, 0.8f, 0.06f);
      var bar1 = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "CrossV", _sign.transform, red);
      bar1.transform.localPosition = new Vector3(0f, 0f, -0.05f);
      bar1.transform.localScale = new Vector3(0.18f, 0.54f, 0.04f);
      var bar2 = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "CrossH", _sign.transform, red);
      bar2.transform.localPosition = new Vector3(0f, 0f, -0.05f);
      bar2.transform.localScale = new Vector3(0.54f, 0.18f, 0.04f);

      _sign.SetActive(false);
    }

    private void Part(PrimitiveType type, Material material, Vector3 position, Vector3 scale, Vector3 euler)
    {
      var part = ArtLibrary.CreatePrimitive(type, type.ToString(), transform, material);
      part.transform.localPosition = position;
      part.transform.localRotation = Quaternion.Euler(euler);
      part.transform.localScale = scale;
    }
  }
}
