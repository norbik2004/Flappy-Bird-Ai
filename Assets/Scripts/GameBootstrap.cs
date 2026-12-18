using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Buduje całą scenę z kodu: gra 2D (Rigidbody2D, kolizje 2D, płaszczyzna XY)
  /// prezentowana w 3D — kamera perspektywiczna, modele 3D, głębia i mgła.
  /// </summary>
  public static class GameBootstrap
  {
    private static readonly Vector3 CameraPosition = new(1.2f, 0.9f, -15.5f);
    private static readonly Vector3 CameraEuler = new(3f, -4.5f, 0f);
    private const float CameraFov = 36f;

    private static readonly string[] Trees =
    {
      "tree_default", "tree_default_dark", "tree_cone", "tree_cone_dark", "tree_blocks", "tree_blocks_dark",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
      if (Object.FindFirstObjectByType<GameManager>() != null)
      {
        return;
      }

      ArtLibrary.ApplyLighting();
      var camera = ConfigureCamera();
      ComputePlayfieldEdges(camera);

      var world = new GameObject("World3D").transform;
      CreateSky(world);
      CreateHaze(world);
      CreateGround(world);
      CreateBackground(world);
      BackgroundDecor.Create(world);

      var seasons = SeasonController.Create();
      RegisterSeasonTints(seasons, world);

      var root = new GameObject("FlappyBirdGame");
      var manager = root.AddComponent<GameManager>();
      var spawner = root.AddComponent<PipeSpawner>();

      var nest = Nest.Create();
      var bird = CreateBird();
      CreateBirdShadow(bird.transform);
      spawner.Initialize(bird.transform);
      CreateBounds();

      var rig = camera.gameObject.AddComponent<CameraRig>();
      rig.Configure(CameraPosition, bird.transform);
      HookFeedback(bird, rig, manager);

      var hud = Hud.Create(GameManager.MaxHealth);
      manager.Bind(bird, spawner, hud, nest);
      manager.SetMenu(MainMenu.Create(manager));
      manager.SetCrowd(PhotoCrowd.Create());
      WindEffect.Create();
    }

    // ------------------------------------------------------------------ kamera

    private static Camera ConfigureCamera()
    {
      var main = Camera.main;
      if (main == null)
      {
        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        main = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
      }

      main.orthographic = false;
      main.fieldOfView = CameraFov;
      main.transform.SetPositionAndRotation(CameraPosition, Quaternion.Euler(CameraEuler));
      main.clearFlags = CameraClearFlags.SolidColor;
      main.backgroundColor = ArtLibrary.SkyHorizon;
      main.nearClipPlane = 0.3f;
      main.farClipPlane = 300f;
      return main;
    }

    /// <summary>Wyznacza X pojawiania/usuwania rur tak, by działo się to poza kadrem (dowolne proporcje ekranu).</summary>
    private static void ComputePlayfieldEdges(Camera camera)
    {
      var plane = new Plane(Vector3.back, Vector3.zero);
      var maxX = float.MinValue;
      var minX = float.MaxValue;
      foreach (var viewport in new[] { new Vector3(0f, 0f), new Vector3(0f, 1f), new Vector3(1f, 0f), new Vector3(1f, 1f) })
      {
        var ray = camera.ViewportPointToRay(viewport);
        if (plane.Raycast(ray, out var distance))
        {
          var x = ray.GetPoint(distance).x;
          maxX = Mathf.Max(maxX, x);
          minX = Mathf.Min(minX, x);
        }
      }

      if (maxX > float.MinValue)
      {
        // Zapas na szerokość kołnierza rury i zmianę proporcji okna (np. 21:9).
        GameWorld.PipeSpawnX = Mathf.Max(11f, maxX + 2.5f);
        GameWorld.PipeDespawnX = Mathf.Min(-13f, minX - 2.5f);
      }
    }

    // ------------------------------------------------------------------ świat

    private static void CreateSky(Transform parent)
    {
      var gradient = ArtLibrary.VerticalGradient(ArtLibrary.SkyHorizon, ArtLibrary.SkyTop, 0.42f);
      var sky = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "Sky", parent, ArtLibrary.Unlit(Color.white, gradient));
      sky.transform.position = new Vector3(-8f, 8f, 140f);
      sky.transform.localScale = new Vector3(320f, 150f, 1f);

      // Chmury: grona spłaszczonych kul, wolniejsze niż świat.
      var clouds = new GameObject("Clouds").transform;
      clouds.SetParent(parent, false);
      clouds.gameObject.AddComponent<ScrollingLayer>().Configure(0.35f, -55f, 110f);
      var cloudMaterial = ArtLibrary.Stylized(new Color(0.97f, 0.98f, 1f), null, 0.5f, 0.6f);
      for (var i = 0; i < 9; i++)
      {
        var cloud = new GameObject($"Cloud_{i}").transform;
        cloud.SetParent(clouds, false);
        cloud.localPosition = new Vector3(-55f + (i * 12.2f) + Random.Range(-3f, 3f), Random.Range(6f, 13f), Random.Range(22f, 45f));
        var puffs = Random.Range(3, 6);
        for (var p = 0; p < puffs; p++)
        {
          var puff = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Puff", cloud, cloudMaterial);
          var size = Random.Range(2.2f, 4f);
          puff.transform.localPosition = new Vector3((p - (puffs * 0.5f)) * 1.7f, Random.Range(-0.4f, 0.6f), Random.Range(-0.8f, 0.8f));
          puff.transform.localScale = new Vector3(size * 1.3f, size * 0.8f, size);
        }
      }
    }

    /// <summary>
    /// Półprzezroczysta mgiełka tuż za płaszczyzną gry (Z = 5,6): rozjaśnia las, wioskę i góry,
    /// żeby ptak, rury i znajdźki (przed nią) lepiej odcinały się od tła.
    /// </summary>
    private static void CreateHaze(Transform parent)
    {
      var haze = ArtLibrary.SkyHorizon;
      var gradient = ArtLibrary.VerticalGradient(new Color(haze.r, haze.g, haze.b, 0.36f), new Color(haze.r, haze.g, haze.b, 0f), 0.5f);
      var quad = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "Haze", parent, ArtLibrary.Unlit(Color.white, gradient));
      quad.transform.position = new Vector3(0f, 2f, 5.6f);
      quad.transform.localScale = new Vector3(140f, 40f, 1f);
    }

    /// <summary>Niebo i mgiełka dostają ton pory roku (np. cieplejsze jesienią, chłodniejsze zimą).</summary>
    private static void RegisterSeasonTints(SeasonController seasons, Transform world)
    {
      foreach (var name in new[] { "Sky", "Haze" })
      {
        var child = world.Find(name);
        var renderer = child != null ? child.GetComponent<MeshRenderer>() : null;
        if (renderer != null)
        {
          seasons.RegisterTinted(renderer.sharedMaterial);
        }
      }
    }

    private static void CreateGround(Transform parent)
    {
      // Daleka łąka aż po horyzont (znika w mgle).
      var meadow = ArtLibrary.CreatePrimitive(
        PrimitiveType.Plane,
        "Meadow",
        parent,
        ArtLibrary.Stylized(new Color(0.42f, 0.74f, 0.4f), null, 0f));
      meadow.transform.position = new Vector3(0f, GameWorld.GroundTopY - 0.05f, 5.2f + 75f);
      meadow.transform.localScale = new Vector3(50f, 1f, 15f);

      // Pas bloków ziemi z trawą (model Kenney) — przewijany razem z rurami.
      const float tile = 2.08f;
      const int tilesPerRow = 16;
      const float startX = -16f;
      var span = tile * tilesPerRow;

      var groundLayer = new GameObject("GroundBlocks").transform;
      groundLayer.SetParent(parent, false);
      groundLayer.gameObject.AddComponent<ScrollingLayer>().Configure(1f, startX - (tile * 0.5f), span);

      float[] rows = { -2.08f, 0f, 2.08f, 4.16f };
      foreach (var z in rows)
      {
        for (var i = 0; i < tilesPerRow; i++)
        {
          var position = new Vector3(startX + (i * tile), GameWorld.GroundTopY - 2f, z);
          var block = MeshLibrary.Spawn("block-grass-large-tall", groundLayer, position, Vector3.one);
          if (block == null)
          {
            block = ArtLibrary.CreatePrimitive(
              PrimitiveType.Cube,
              "Block",
              groundLayer,
              ArtLibrary.Stylized(new Color(0.45f, 0.78f, 0.35f)));
            block.transform.localPosition = position + new Vector3(0f, 1f, 0f);
            block.transform.localScale = new Vector3(tile, 2f, tile);
          }
        }
      }

      // Trawa, kwiaty i kamienie na podłożu (z dala od płaszczyzny lotu Z = 0).
      var decor = new GameObject("GroundDecor").transform;
      decor.SetParent(parent, false);
      decor.gameObject.AddComponent<ScrollingLayer>().Configure(1f, startX - tile, span);
      GroundDecorBuilder.Populate(decor, startX - (tile * 0.5f), span);
    }

    private static void CreateBackground(Transform parent)
    {
      // Las za polem gry.
      var forest = new GameObject("Forest").transform;
      forest.SetParent(parent, false);
      forest.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -34f, 68f);
      for (var i = 0; i < 34; i++)
      {
        var name = Trees[Random.Range(0, Trees.Length)];
        var x = -34f + (i * 2f) + Random.Range(-0.6f, 0.6f);
        var z = Random.Range(8.2f, 11.5f);
        var scale = Random.Range(2.6f, 4.4f);
        var tree = MeshLibrary.SpawnTree(name, forest, new Vector3(x, GameWorld.GroundTopY - 0.05f, z), Vector3.one * scale, Random.Range(0f, 360f), 0.4f);
        if (tree == null)
        {
          var cone = ArtLibrary.CreatePrimitive(PrimitiveType.Capsule, "Tree", forest, ArtLibrary.Stylized(new Color(0.2f, 0.6f, 0.45f)));
          cone.transform.localPosition = new Vector3(x, GameWorld.GroundTopY + scale * 0.5f, z);
          cone.transform.localScale = new Vector3(scale * 0.4f, scale * 0.5f, scale * 0.4f);
        }
      }

      // Łagodne wzgórza na horyzoncie (mgła daje efekt oddalenia).
      var hills = new GameObject("Hills").transform;
      hills.SetParent(parent, false);
      hills.gameObject.AddComponent<ScrollingLayer>().Configure(1f, -70f, 140f);
      var hillColors = new[] { new Color(0.36f, 0.66f, 0.5f), new Color(0.4f, 0.7f, 0.45f), new Color(0.32f, 0.6f, 0.52f) };
      for (var i = 0; i < 9; i++)
      {
        var hill = ArtLibrary.CreatePrimitive(
          PrimitiveType.Sphere,
          $"Hill_{i}",
          hills,
          ArtLibrary.Stylized(hillColors[i % hillColors.Length], null, 0.1f));
        var width = Random.Range(22f, 36f);
        hill.transform.localPosition = new Vector3(-70f + (i * 15.5f) + Random.Range(-3f, 3f), GameWorld.GroundTopY - 2f, Random.Range(52f, 64f));
        hill.transform.localScale = new Vector3(width, Random.Range(9f, 16f), Random.Range(12f, 18f));
      }
    }

    // ------------------------------------------------------------------ ptak

    private static BirdController CreateBird()
    {
      var birdObject = new GameObject("Bird");
      birdObject.transform.position = new Vector3(GameWorld.BirdX, GameWorld.BirdStartY, 0f);

      // Fizyka 2D (Rigidbody2D musi być przed BirdController — RequireComponent).
      birdObject.AddComponent<Rigidbody2D>();
      birdObject.AddComponent<CircleCollider2D>().radius = 0.32f;
      var controller = birdObject.AddComponent<BirdController>();
      birdObject.AddComponent<BirdCollisionRelay>();
      var visualComponent = birdObject.AddComponent<BirdVisual>();

      var visual = new GameObject("Visual").transform;
      visual.SetParent(birdObject.transform, false);

      if (!TryCreateJayModel(visual, visualComponent) && !TryCreateLegacyModel(visual, visualComponent))
      {
        var body = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "BirdFallback", visual, ArtLibrary.StylizedFixed(new Color(1f, 0.8f, 0.2f)));
        body.transform.localScale = Vector3.one * 0.7f;
        visualComponent.Configure(visual, null, 0f);
      }

      return controller;
    }

    /// <summary>
    /// Główny model: "Bird" (Quaternius, CC0, poly.pizza). Model jest w pozie siedzącej,
    /// więc pochylamy go do lotu i dokładamy machające skrzydełka.
    /// </summary>
    private static bool TryCreateJayModel(Transform visual, BirdVisual visualComponent)
    {
      var model = MeshLibrary.Load("bird_jay");
      if (model == null)
      {
        return false;
      }

      var bounds = model.Mesh.bounds;
      var scale = 1.05f / Mathf.Max(0.01f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
// Ptak ma stały wygląd niezależnie od pory roku (zielona głowa nie może "jesienieć").
      var go = MeshLibrary.Spawn(
        "bird_jay",
        visual,
        -bounds.center * scale,
        Vector3.one * scale,
        0f,
        (_, material) => ArtLibrary.StylizedFixed(
          material.GetColor("_BaseColor"),
          material.GetTexture("_BaseMap") as Texture2D,
          0.15f));

      // Dwusegmentowe skrzydła z "piórami" (WingBuilder) w kolorach modelu.
      var inner = new Color(0.24f, 0.52f, 0.7f);
      var outer = new Color(0.16f, 0.36f, 0.56f);
      // Bark dobrany z pomiarów siatki bird_jay (współrzędne modelu): duża głowa zajmuje y > −0.05 i z > 0,
      // tułów to y −0.3…−0.12, z −0.2…0.15, pół-szerokość ≈ 0.16. Zawias leży na górnej części boku tułowia,
      // tuż pod grzbietem (y −0.14), na środku tułowia i trochę przed jego środkiem, ale za głową (z −0.07),
      // żeby podniesione skrzydło nie wchodziło w głowę. x = 0.11 → zawias lekko wpuszczony w korpus.
      var shoulder = new Vector3(0.06f, -0.13f, -0.03f);
      var wings = new[]
      {
        WingBuilder.Create(go.transform, -1f, shoulder, inner, outer, 0.85f),
        WingBuilder.Create(go.transform, 1f, shoulder, inner, outer, 0.85f),
      };
      visualComponent.Configure(visual, wings, 28f);
      return true;
    }

    /// <summary>Zapasowy model bird.obj (skrzydła wyginane deformacją siatki).</summary>
    private static bool TryCreateLegacyModel(Transform visual, BirdVisual visualComponent)
    {
      var model = MeshLibrary.Load("bird");
      if (model == null)
      {
        return false;
      }

      var bounds = model.Mesh.bounds;
      var scale = 1f / Mathf.Max(0.01f, bounds.size.z);
      var go = MeshLibrary.Spawn("bird", visual, -bounds.center * scale, Vector3.one * scale);
      AddEyes(go.transform);
      visualComponent.Configure(visual, null, 0f);
      return true;
    }

    /// <summary>Oczy w przestrzeni modelu bird.obj (głowa z przodu, oś +Z).</summary>
    private static void AddEyes(Transform model)
    {
      var white = ArtLibrary.StylizedFixed(Color.white, null, 0.1f);
      var black = ArtLibrary.StylizedFixed(new Color(0.08f, 0.08f, 0.1f), null, 0.6f);
      foreach (var side in new[] { -1f, 1f })
      {
        var eye = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Eye", model, white);
        eye.transform.localPosition = new Vector3(side * 0.6f, 0.85f, 1.0f);
        eye.transform.localScale = Vector3.one * 0.42f;

        var pupil = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Pupil", eye.transform, black);
        pupil.transform.localPosition = new Vector3(side * 0.3f, 0.05f, 0.25f);
        pupil.transform.localScale = Vector3.one * 0.55f;
      }
    }

    private static void CreateBirdShadow(Transform bird)
    {
      var material = ArtLibrary.Unlit(new Color(0.05f, 0.12f, 0.08f, 0.45f), ArtLibrary.RadialBlob());
      var shadow = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "BirdShadow", null, material);
      shadow.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
      shadow.AddComponent<BirdShadow>().Configure(bird, material, 0.45f);
    }

    private static void HookFeedback(BirdController bird, CameraRig rig, GameManager manager)
    {
      bird.Flapped += () =>
        FxBurst.Spawn(
          bird.transform.position + new Vector3(-0.35f, -0.15f, 0f),
          4,
          Color.white,
          PrimitiveType.Sphere,
          0.12f,
          0.8f,
          0.35f,
          0f,
          new Vector3(-1.5f, -0.6f, 0f));

      // Utrata HP (bez śmierci): kilka piór i lekkie potrząśnięcie kamerą.
      bird.Hit += () =>
      {
        FxBurst.Spawn(bird.transform.position, 7, new Color(0.3f, 0.6f, 0.85f), PrimitiveType.Cube, 0.1f, 3f, 0.7f, 6f, new Vector3(-1f, 1f, 0f));
        rig.Shake(0.15f, 0.25f);
      };

      bird.Died += () =>
      {
        FxBurst.Spawn(
          bird.transform.position,
          16,
          new Color(0.3f, 0.6f, 0.85f),
          PrimitiveType.Cube,
          0.12f,
          4f,
          0.9f,
          9f,
          new Vector3(0f, 2f, 0f));
        rig.Shake(0.3f, 0.4f);
      };

      manager.PickupCollected += _ => rig.Shake(0.05f, 0.15f);
    }

    private static void CreateBounds()
    {
      CreateInvisibleBound("GroundCollider", new Vector3(0f, GameWorld.GroundTopY - 0.5f, 0f), new Vector3(60f, 1f, 1f), HazardKind.Ground);
      CreateInvisibleBound("CeilingCollider", new Vector3(0f, GameWorld.CeilingBottomY + 0.35f, 0f), new Vector3(60f, 1f, 1f), HazardKind.Ceiling);
    }

    private static void CreateInvisibleBound(string name, Vector3 position, Vector3 scale, HazardKind kind)
    {
      var bound = new GameObject(name);
      bound.transform.position = position;
      bound.transform.localScale = scale;
      bound.AddComponent<BoxCollider2D>().size = Vector2.one;
      bound.AddComponent<Hazard>().Kind = kind;
    }
  }
}
