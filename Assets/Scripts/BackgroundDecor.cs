using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Dodatkowe elementy tła (wszystkie poza płaszczyzną gry Z = 0, bez kolizji):
  /// słońce, tęcza, góry, wioska, rzeka z mostkami, pola, wiatraki, balony, klucze ptaków, krzaki i płot.
  /// </summary>
  public static class BackgroundDecor
  {
    private static readonly string[] HouseTrees = { "tree_default", "tree_default_dark", "tree_cone", "tree_blocks" };

    public static void Create(Transform parent)
    {
      CreateSun(parent);
      CreateMountains(parent);
      CreateWindmills(parent);
      CreateBalloons(parent);
      CreateBushesAndFence(parent);
      CreateRiver(parent);
      CreateFields(parent);
      CreateVillage(parent);
      CreateFlocks(parent);
      CreateHighClouds(parent);
    }

    private static void CreateSun(Transform parent)
    {
      var sun = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "Sun", parent, ArtLibrary.Unlit(new Color(1f, 0.96f, 0.75f, 0.95f), ArtLibrary.RadialBlob()));
      sun.transform.position = new Vector3(26f, 26f, 130f);
      sun.transform.localScale = Vector3.one * 30f;
      var glow = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "SunGlow", parent, ArtLibrary.Unlit(new Color(1f, 0.9f, 0.6f, 0.35f), ArtLibrary.RadialBlob()));
      glow.transform.position = new Vector3(26f, 26f, 131f);
      glow.transform.localScale = Vector3.one * 70f;
    }

    private static void CreateMountains(Transform parent)
    {
      var layer = new GameObject("Mountains").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -110f, 220f);

      var rock = new[]
      {
        ArtLibrary.Stylized(new Color(0.46f, 0.52f, 0.66f), null, 0.15f),
        ArtLibrary.Stylized(new Color(0.52f, 0.56f, 0.7f), null, 0.15f),
      };
      var snow = ArtLibrary.Stylized(new Color(0.96f, 0.97f, 1f), null, 0.3f);

      for (var i = 0; i < 11; i++)
      {
        var peak = new GameObject($"Mountain_{i}").transform;
        peak.SetParent(layer, false);
        peak.localPosition = new Vector3(-110f + (i * 20f) + Random.Range(-5f, 5f), GameWorld.GroundTopY - 1f, Random.Range(62f, 78f));
        // Romb z obróconego sześcianu (ostry szczyt), rozciągnięty skalą rodzica; śnieżna czapa na szczycie.
        peak.localScale = new Vector3(Random.Range(26f, 36f), Random.Range(22f, 34f), Random.Range(14f, 20f));

        var body = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Rock", peak, rock[i % rock.Length]);
        body.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        const float capSize = 0.3f;
        var cap = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Snow", peak, snow);
        cap.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        cap.transform.localPosition = new Vector3(0f, 0.7071f * (1f - capSize) + 0.005f, 0f);
        cap.transform.localScale = new Vector3(capSize, capSize, 1.04f);
      }
    }

    private static void CreateWindmills(Transform parent)
    {
      var layer = new GameObject("Windmills").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -60f, 120f);

      var wall = ArtLibrary.Stylized(new Color(0.95f, 0.92f, 0.85f), null, 0.3f);
      var roof = ArtLibrary.Stylized(new Color(0.75f, 0.3f, 0.25f), null, 0.3f);
      var wood = ArtLibrary.Stylized(new Color(0.55f, 0.4f, 0.28f), null, 0.2f);
      var sail = ArtLibrary.Stylized(new Color(0.98f, 0.96f, 0.9f), null, 0.3f);

      for (var i = 0; i < 3; i++)
      {
        var mill = new GameObject($"Windmill_{i}").transform;
        mill.SetParent(layer, false);
        mill.localPosition = new Vector3(-60f + (i * 40f) + Random.Range(-8f, 8f), GameWorld.GroundTopY, Random.Range(34f, 40f));
        mill.localScale = Vector3.one * Random.Range(1.3f, 1.7f);

        var tower = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Tower", mill, wall);
        tower.transform.localPosition = new Vector3(0f, 3f, 0f);
        tower.transform.localScale = new Vector3(2.2f, 3f, 2.2f);
        var top = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Roof", mill, roof);
        top.transform.localPosition = new Vector3(0f, 6f, 0f);
        top.transform.localScale = new Vector3(2.6f, 2.2f, 2.6f);
        var door = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Door", mill, wood);
        door.transform.localPosition = new Vector3(0f, 0.7f, -1.05f);
        door.transform.localScale = new Vector3(0.7f, 1.4f, 0.2f);

        // Śmigła obracające się wokół osi patrzącej na kamerę.
        var hub = new GameObject("Hub").transform;
        hub.SetParent(mill, false);
        hub.localPosition = new Vector3(0f, 5.8f, -1.5f);
        hub.gameObject.AddComponent<Spinner>().Configure(new Vector3(0f, 0f, Random.Range(35f, 55f)));
        var axle = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Axle", hub, wood);
        axle.transform.localScale = Vector3.one * 0.5f;
        for (var b = 0; b < 4; b++)
        {
          var arm = new GameObject("Arm").transform;
          arm.SetParent(hub, false);
          arm.localRotation = Quaternion.Euler(0f, 0f, b * 90f);
          var beam = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Beam", arm, wood);
          beam.transform.localPosition = new Vector3(0f, 2f, 0f);
          beam.transform.localScale = new Vector3(0.15f, 4f, 0.1f);
          var cloth = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Sail", arm, sail);
          cloth.transform.localPosition = new Vector3(0.45f, 2.4f, 0.02f);
          cloth.transform.localScale = new Vector3(0.8f, 3f, 0.05f);
        }
      }
    }

    private static void CreateBalloons(Transform parent)
    {
      var layer = new GameObject("Balloons").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(0.6f, -70f, 140f);

      var colors = new[]
      {
        new Color(0.95f, 0.35f, 0.3f), new Color(1f, 0.78f, 0.25f), new Color(0.45f, 0.6f, 0.95f), new Color(0.6f, 0.85f, 0.4f),
      };
      var basket = ArtLibrary.Stylized(new Color(0.55f, 0.38f, 0.22f), null, 0.2f);
      var rope = ArtLibrary.Stylized(new Color(0.35f, 0.28f, 0.2f), null, 0f);

      for (var i = 0; i < 4; i++)
      {
        var balloon = new GameObject($"Balloon_{i}").transform;
        balloon.SetParent(layer, false);
        balloon.localPosition = new Vector3(-70f + (i * 35f) + Random.Range(-6f, 6f), Random.Range(7f, 14f), Random.Range(30f, 50f));
        balloon.gameObject.AddComponent<Bobber>().Configure(Random.Range(0.4f, 0.8f), Random.Range(0.3f, 0.5f));

        var color = colors[i % colors.Length];
        var envelope = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Envelope", balloon, ArtLibrary.Stylized(color, null, 0.5f));
        envelope.transform.localScale = new Vector3(3f, 3.4f, 3f);
        var stripe = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Stripe", balloon, ArtLibrary.Stylized(Color.Lerp(color, Color.white, 0.6f), null, 0.5f));
        stripe.transform.localScale = new Vector3(3.05f, 1f, 3.05f);
        var neck = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Neck", balloon, ArtLibrary.Stylized(color * 0.8f, null, 0.3f));
        neck.transform.localPosition = new Vector3(0f, -1.75f, 0f);
        neck.transform.localScale = new Vector3(1.2f, 0.3f, 1.2f);
        var box = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Basket", balloon, basket);
        box.transform.localPosition = new Vector3(0f, -2.9f, 0f);
        box.transform.localScale = new Vector3(0.7f, 0.55f, 0.7f);
        for (var r = -1; r <= 1; r += 2)
        {
          var line = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Rope", balloon, rope);
          line.transform.localPosition = new Vector3(r * 0.4f, -2.3f, 0f);
          line.transform.localRotation = Quaternion.Euler(0f, 0f, r * 15f);
          line.transform.localScale = new Vector3(0.04f, 0.9f, 0.04f);
        }
      }
    }

    private static void CreateBushesAndFence(Transform parent)
    {
      const float minX = -18f;
      const float span = 36f;

      var bushes = new GameObject("Bushes").transform;
      bushes.SetParent(parent, false);
      bushes.gameObject.AddComponent<ScrollingLayer>().Configure(1f, minX, span);
      var greens = new[]
      {
        ArtLibrary.Stylized(new Color(0.28f, 0.6f, 0.3f), null, 0.35f),
        ArtLibrary.Stylized(new Color(0.36f, 0.68f, 0.3f), null, 0.35f),
      };
      var berry = ArtLibrary.Stylized(new Color(0.9f, 0.25f, 0.3f), null, 0.5f);
      for (var i = 0; i < 9; i++)
      {
        var bush = new GameObject($"Bush_{i}").transform;
        bush.SetParent(bushes, false);
        bush.localPosition = new Vector3(minX + (i * (span / 9f)) + Random.Range(-1f, 1f), GameWorld.GroundTopY, Random.Range(5.5f, 7f));
        var puffs = Random.Range(3, 5);
        for (var p = 0; p < puffs; p++)
        {
          var puff = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Leaf", bush, greens[(i + p) % 2]);
          var size = Random.Range(0.9f, 1.4f);
          puff.transform.localPosition = new Vector3((p - (puffs * 0.5f)) * 0.6f, size * 0.35f, Random.Range(-0.3f, 0.3f));
          puff.transform.localScale = Vector3.one * size;
        }

        if (Random.value < 0.5f)
        {
          for (var b = 0; b < 4; b++)
          {
            var dot = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Berry", bush, berry);
            dot.transform.localPosition = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 0.9f), -0.55f);
            dot.transform.localScale = Vector3.one * 0.14f;
          }
        }
      }

      // Drewniany płot za polem gry.
      var fence = new GameObject("Fence").transform;
      fence.SetParent(parent, false);
      fence.gameObject.AddComponent<ScrollingLayer>().Configure(1f, minX, span);
      var wood = ArtLibrary.Stylized(new Color(0.68f, 0.5f, 0.32f), null, 0.25f);
      const float post = 1.5f;
      var count = Mathf.RoundToInt(span / post);
      for (var i = 0; i < count; i++)
      {
        var segment = new GameObject($"Fence_{i}").transform;
        segment.SetParent(fence, false);
        segment.localPosition = new Vector3(minX + (i * post), GameWorld.GroundTopY, 4.6f);
        var pole = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Post", segment, wood);
        pole.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        pole.transform.localScale = new Vector3(0.16f, 1.1f, 0.16f);
        for (var r = 0; r < 2; r++)
        {
          var rail = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Rail", segment, wood);
          rail.transform.localPosition = new Vector3(post * 0.5f, 0.4f + (r * 0.45f), 0f);
          rail.transform.localScale = new Vector3(post, 0.1f, 0.06f);
        }
      }
    }

    /// <summary>Rzeka płynąca w poprzek łąki, z drewnianymi mostkami przesuwanymi razem ze światem.</summary>
    private static void CreateRiver(Transform parent)
    {
      var water = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "River", parent, ArtLibrary.Stylized(new Color(0.36f, 0.64f, 0.9f), null, 0.5f, 0.9f));
      water.transform.position = new Vector3(0f, GameWorld.GroundTopY - 0.03f, 28f);
      water.transform.localScale = new Vector3(400f, 0.05f, 3.6f);

      var bank = ArtLibrary.Stylized(new Color(0.82f, 0.72f, 0.5f), null, 0.1f, 0.9f);
      foreach (var z in new[] { 26f, 30f })
      {
        var edge = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Bank", parent, bank);
        edge.transform.position = new Vector3(0f, GameWorld.GroundTopY - 0.035f, z);
        edge.transform.localScale = new Vector3(400f, 0.04f, 0.5f);
      }

      var bridges = new GameObject("Bridges").transform;
      bridges.SetParent(parent, false);
      bridges.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -60f, 120f);
      var wood = ArtLibrary.Stylized(new Color(0.62f, 0.45f, 0.28f), null, 0.25f, 0.9f);
      for (var i = 0; i < 2; i++)
      {
        var bridge = new GameObject($"Bridge_{i}").transform;
        bridge.SetParent(bridges, false);
        bridge.localPosition = new Vector3(-30f + (i * 60f) + Random.Range(-6f, 6f), GameWorld.GroundTopY, 28f);
        var deck = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Deck", bridge, wood);
        deck.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        deck.transform.localScale = new Vector3(2.2f, 0.18f, 5f);
        for (var side = -1; side <= 1; side += 2)
        {
          var rail = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Rail", bridge, wood);
          rail.transform.localPosition = new Vector3(side * 1.0f, 0.55f, 0f);
          rail.transform.localScale = new Vector3(0.1f, 0.1f, 5f);
          for (var p = -2; p <= 2; p++)
          {
            var post = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Post", bridge, wood);
            post.transform.localPosition = new Vector3(side * 1.0f, 0.35f, p * 1f);
            post.transform.localScale = new Vector3(0.12f, 0.5f, 0.12f);
          }
        }
      }
    }

    /// <summary>Patchwork pól uprawnych na dalekiej łące (pasy w różnych odcieniach).</summary>
    private static void CreateFields(Transform parent)
    {
      var layer = new GameObject("Fields").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -70f, 140f);

      var palette = new[]
      {
        new Color(0.78f, 0.78f, 0.38f), new Color(0.55f, 0.76f, 0.35f), new Color(0.86f, 0.7f, 0.34f),
        new Color(0.45f, 0.7f, 0.42f), new Color(0.7f, 0.52f, 0.38f),
      };

      for (var i = 0; i < 9; i++)
      {
        var baseColor = palette[Random.Range(0, palette.Length)];
        var field = new GameObject($"Field_{i}").transform;
        field.SetParent(layer, false);
        field.localPosition = new Vector3(-70f + (i * 15.5f) + Random.Range(-2f, 2f), GameWorld.GroundTopY - 0.02f, Random.Range(46f, 52f));
        var stripes = Random.Range(4, 7);
        var width = Random.Range(10f, 14f);
        for (var s = 0; s < stripes; s++)
        {
          var stripe = ArtLibrary.CreatePrimitive(
            PrimitiveType.Cube,
            "Stripe",
            field,
            ArtLibrary.Stylized(Color.Lerp(baseColor, baseColor * 0.78f, s % 2), null, 0f, 1f));
          var w = width / stripes;
          stripe.transform.localPosition = new Vector3((s - ((stripes - 1) * 0.5f)) * w, 0f, 0f);
          stripe.transform.localScale = new Vector3(w * 0.96f, 0.04f, Random.Range(8f, 12f));
        }
      }
    }

    /// <summary>Wioska: domki z dachami i kominami za rzeką, z dymem unoszącym się z komina.</summary>
    private static void CreateVillage(Transform parent)
    {
      var layer = new GameObject("Village").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -58f, 110.4f);

      var walls = new[]
      {
        new Color(0.96f, 0.9f, 0.78f), new Color(0.92f, 0.8f, 0.66f), new Color(0.82f, 0.9f, 0.95f), new Color(0.95f, 0.84f, 0.84f),
      };
      var roofs = new[]
      {
        new Color(0.78f, 0.3f, 0.26f), new Color(0.35f, 0.4f, 0.58f), new Color(0.6f, 0.35f, 0.25f), new Color(0.3f, 0.5f, 0.4f),
      };
      var accents = new[]
      {
        new Color(0.3f, 0.55f, 0.75f), new Color(0.35f, 0.65f, 0.4f), new Color(0.8f, 0.45f, 0.3f), new Color(0.55f, 0.4f, 0.7f),
      };
      var smokeMaterial = ArtLibrary.Stylized(new Color(0.92f, 0.92f, 0.95f), null, 0.5f, 0.7f);

      // Stały wzór stylów (chatka, wysoki dom, stodoła, kościółek...) — każdy z innymi kolorami.
      var styles = new[] { 0, 1, 0, 2, 3, 1, 0, 2 };
      for (var i = 0; i < styles.Length; i++)
      {
        var slot = new GameObject($"Plot_{i}").transform;
        slot.SetParent(layer, false);
        slot.localPosition = new Vector3(-55f + (i * 13.8f) + Random.Range(-2f, 2f), GameWorld.GroundTopY, Random.Range(18f, 21f));
        slot.localRotation = Quaternion.Euler(0f, Random.Range(-10f, 10f), 0f);
        slot.localScale = Vector3.one * Random.Range(1.25f, 1.6f);

        var style = styles[i];
        var house = HouseBuilder.Create(slot, style, walls[(i * 3) % walls.Length], roofs[(i * 5) % roofs.Length], accents[i % accents.Length]);

        // Dym z komina (chatka i wysoki dom).
        if (style == 0 || style == 1)
        {
          var chimneyTop = style == 0 ? new Vector3(0.85f, 3.15f, 0.2f) : new Vector3(-0.8f, 5.0f, 0.2f);
          for (var p = 0; p < 3; p++)
          {
            var puff = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Smoke", house, smokeMaterial);
            puff.transform.localPosition = chimneyTop;
            puff.transform.localScale = Vector3.one * 0.4f;
            puff.AddComponent<SmokePuff>().Configure(p / 3f);
          }
        }

        // Drzewo obok domu: ten sam model i ta sama logika pór roku co w lesie (jednolity styl pnia i korony).
        var side = Random.value < 0.5f ? -3.8f : 3.8f;
        var species = HouseTrees[Random.Range(0, HouseTrees.Length)];
        MeshLibrary.SpawnTree(species, slot, new Vector3(side, 0f, Random.Range(-0.5f, 0.6f)), Vector3.one * Random.Range(1.5f, 1.9f), Random.Range(0f, 360f), 0.4f);
      }
    }

    private static void CreateFlocks(Transform parent)
    {
      var flocks = new GameObject("Flocks").transform;
      flocks.SetParent(parent, false);
      Flock.Create(flocks, new Vector3(-30f, 9f, 34f), 7, new Color(0.18f, 0.2f, 0.3f), 5f);
      Flock.Create(flocks, new Vector3(15f, 12.5f, 48f), 5, new Color(0.22f, 0.24f, 0.34f), 4f);
      Flock.Create(flocks, new Vector3(50f, 7.5f, 26f), 3, new Color(0.15f, 0.17f, 0.26f), 6f);
    }

    /// <summary>Wysokie, rozciągnięte smugi chmur — druga, wolniejsza warstwa nieba.</summary>
    private static void CreateHighClouds(Transform parent)
    {
      var layer = new GameObject("HighClouds").transform;
      layer.SetParent(parent, false);
      layer.gameObject.AddComponent<ScrollingLayer>().Configure(0.15f, -90f, 180f);
      var material = ArtLibrary.Stylized(new Color(1f, 0.97f, 0.95f), null, 0.4f, 0.5f);
      for (var i = 0; i < 8; i++)
      {
        var streak = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, $"Streak_{i}", layer, material);
        streak.transform.localPosition = new Vector3(-90f + (i * 22.5f) + Random.Range(-4f, 4f), Random.Range(14f, 24f), Random.Range(75f, 100f));
        streak.transform.localScale = new Vector3(Random.Range(14f, 24f), Random.Range(1.2f, 2.2f), Random.Range(3f, 5f));
      }
    }
  }

  /// <summary>Kulka dymu z komina: unosi się, rośnie i znika w pętli.</summary>
  public sealed class SmokePuff : MonoBehaviour
  {
    private Vector3 _start;
    private float _t;

    public void Configure(float offset)
    {
      _start = transform.localPosition;
      _t = offset;
    }

    private void Update()
    {
      _t = Mathf.Repeat(_t + (Time.deltaTime * 0.22f), 1f);
      transform.localPosition = _start + new Vector3(_t * 0.9f, (_t - 0.3f) * 1.8f, 0f);
      transform.localScale = Vector3.one * (0.3f + (_t * 0.9f)) * Mathf.Clamp01(Mathf.Min(_t * 6f, (1f - _t) * 3f));
    }
  }
}
