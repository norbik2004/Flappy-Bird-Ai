using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Wyposażenie podłoża w czytelnym układzie (zamiast losowego rozsypania):
  ///  • pas przedni (Z ≈ −2.6): równy rząd kępek trawy,
  ///  • ścieżka (Z ≈ −1.6): kamienne płyty co ok. 1,5 jednostki,
  ///  • pas środkowy (Z ≈ 1.2): rzadka trawa i kwiaty,
  ///  • pas tylny (Z ≈ 2.3): cztery "scenki" na okres (skały, kłoda z grzybami, kwiaty, pniak) w równych odstępach.
  /// Tor lotu (Z ≈ 0) i okolice płotu (Z ≈ 4.6) zostają wolne — kamienie nie dotykają płotu.
  /// </summary>
  public static class GroundDecorBuilder
  {
    private const float LaneFront = -2.6f;
    private const float LanePath = -1.6f;
    private const float LaneMid = 1.2f;
    private const float LaneBack = 2.3f;

    private static readonly string[] Tufts = { "grass_large", "grass_leafs" };
    private static readonly string[] Flowers = { "flower_purpleA", "flower_purpleB", "flower_purpleC" };
    private static readonly string[] Rocks = { "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD" };

    private enum Vignette
    {
      Rocks,
      LogAndMushrooms,
      FlowerPatch,
      StumpAndMushrooms,
    }

    public static void Populate(Transform decor, float startX, float span)
    {
      var y = GameWorld.GroundTopY;

      // Pas przedni: równy rząd trawy.
      const float tuftStep = 1.7f;
      for (var x = startX + 0.4f; x < startX + span - 0.1f; x += tuftStep)
      {
        MeshLibrary.Spawn(
          Tufts[Mathf.RoundToInt((x - startX) / tuftStep) % Tufts.Length],
          decor,
          new Vector3(x + Random.Range(-0.12f, 0.12f), y, LaneFront + Random.Range(-0.1f, 0.1f)),
          Vector3.one * Random.Range(2.3f, 2.7f),
          Random.Range(0f, 360f));
      }

      // Ścieżka z płyt.
      var stone = ArtLibrary.Stylized(new Color(0.68f, 0.68f, 0.7f), null, 0.15f);
      const float stoneStep = 1.5f;
      for (var x = startX + 0.2f; x < startX + span - 0.1f; x += stoneStep)
      {
        var plate = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Stepping", decor, stone);
        plate.transform.localPosition = new Vector3(x, y + 0.02f, LanePath + Random.Range(-0.06f, 0.06f));
        plate.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 180f), 0f);
        plate.transform.localScale = new Vector3(0.62f, 0.025f, 0.46f);
      }

      // Pas środkowy: rzadka trawa, co trzeci element — kwiatek.
      const float midStep = 2.9f;
      var index = 0;
      for (var x = startX + 1.0f; x < startX + span - 0.1f; x += midStep, index++)
      {
        var name = index % 3 == 2 ? Flowers[Random.Range(0, Flowers.Length)] : Tufts[index % Tufts.Length];
        MeshLibrary.Spawn(name, decor, new Vector3(x, y, LaneMid + Random.Range(-0.15f, 0.15f)), Vector3.one * Random.Range(2.4f, 2.9f), Random.Range(0f, 360f));
      }

      // Pas tylny: cztery scenki, każda inna niż poprzednia, w równych odstępach.
      const int count = 4;
      var order = new[] { Vignette.Rocks, Vignette.LogAndMushrooms, Vignette.FlowerPatch, Vignette.StumpAndMushrooms };
      for (var i = order.Length - 1; i > 0; i--)
      {
        var j = Random.Range(0, i + 1);
        (order[i], order[j]) = (order[j], order[i]);
      }

      var spacing = span / count;
      for (var i = 0; i < count; i++)
      {
        var center = new Vector3(startX + (spacing * (i + 0.5f)) + Random.Range(-0.5f, 0.5f), y, LaneBack);
        BuildVignette(decor, order[i % order.Length], center);
      }
    }

    private static void BuildVignette(Transform decor, Vignette kind, Vector3 center)
    {
      switch (kind)
      {
        case Vignette.Rocks:
          MeshLibrary.Spawn(Rocks[Random.Range(0, Rocks.Length)], decor, center, Vector3.one * 1.3f, Random.Range(0f, 360f));
          MeshLibrary.Spawn(Rocks[Random.Range(0, Rocks.Length)], decor, center + new Vector3(0.95f, 0f, -0.2f), Vector3.one * 0.7f, Random.Range(0f, 360f));
          MeshLibrary.Spawn(Tufts[0], decor, center + new Vector3(-0.9f, 0f, -0.15f), Vector3.one * 2.4f, Random.Range(0f, 360f));
          Pebbles(decor, center + new Vector3(0.2f, 0f, -0.75f), 3);
          break;

        case Vignette.LogAndMushrooms:
          Log(decor, center, 1.2f);
          Mushroom(decor, center + new Vector3(0.95f, 0f, -0.15f), 1f);
          Mushroom(decor, center + new Vector3(1.2f, 0f, 0.1f), 0.7f);
          Mushroom(decor, center + new Vector3(0.75f, 0f, 0.15f), 0.8f);
          break;

        case Vignette.FlowerPatch:
          for (var f = 0; f < 6; f++)
          {
            var angle = (f / 6f) * Mathf.PI * 2f;
            var offset = new Vector3(Mathf.Cos(angle) * 0.55f, 0f, Mathf.Sin(angle) * 0.4f);
            MeshLibrary.Spawn(Flowers[f % Flowers.Length], decor, center + offset, Vector3.one * 2.8f, Random.Range(0f, 360f));
          }

          MeshLibrary.Spawn(Tufts[1], decor, center, Vector3.one * 2.5f, Random.Range(0f, 360f));
          break;

        default:
          Stump(decor, center);
          Mushroom(decor, center + new Vector3(0.7f, 0f, -0.1f), 0.9f);
          Mushroom(decor, center + new Vector3(0.95f, 0f, 0.1f), 0.65f);
          MeshLibrary.Spawn(Tufts[0], decor, center + new Vector3(-0.75f, 0f, 0f), Vector3.one * 2.4f, Random.Range(0f, 360f));
          break;
      }
    }

    private static void Pebbles(Transform decor, Vector3 center, int count)
    {
      var pebble = ArtLibrary.Stylized(new Color(0.6f, 0.6f, 0.62f), null, 0.2f);
      for (var p = 0; p < count; p++)
      {
        var rock = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Pebble", decor, pebble);
        var size = Random.Range(0.14f, 0.24f);
        rock.transform.localPosition = center + new Vector3(p * 0.3f - 0.3f, size * 0.25f, Random.Range(-0.1f, 0.1f));
        rock.transform.localScale = new Vector3(size, size * 0.55f, size * 0.85f);
      }
    }

    private static void Mushroom(Transform decor, Vector3 position, float size)
    {
      var cap = ArtLibrary.Stylized(new Color(0.85f, 0.25f, 0.22f), null, 0.4f);
      var stem = ArtLibrary.Stylized(new Color(0.96f, 0.93f, 0.85f), null, 0.3f);
      var dot = ArtLibrary.Stylized(Color.white, null, 0.3f);

      var trunk = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Stem", decor, stem);
      trunk.transform.localPosition = position + new Vector3(0f, 0.14f * size, 0f);
      trunk.transform.localScale = new Vector3(0.1f * size, 0.14f * size, 0.1f * size);
      var head = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Cap", decor, cap);
      head.transform.localPosition = position + new Vector3(0f, 0.3f * size, 0f);
      head.transform.localScale = new Vector3(0.34f * size, 0.2f * size, 0.34f * size);
      for (var d = 0; d < 3; d++)
      {
        var spot = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Spot", decor, dot);
        var angle = d * 2.1f;
        spot.transform.localPosition = position + new Vector3(Mathf.Cos(angle) * 0.1f * size, 0.37f * size, Mathf.Sin(angle) * 0.1f * size);
        spot.transform.localScale = Vector3.one * (0.05f * size);
      }
    }

    private static void Log(Transform decor, Vector3 position, float length)
    {
      var bark = ArtLibrary.Stylized(new Color(0.45f, 0.3f, 0.2f), null, 0.2f);
      var wood = ArtLibrary.Stylized(new Color(0.78f, 0.6f, 0.4f), null, 0.2f);
      var log = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Log", decor, bark);
      log.transform.localPosition = position + new Vector3(0f, 0.17f, 0f);
      log.transform.localRotation = Quaternion.Euler(0f, Random.Range(-15f, 15f), 90f);
      log.transform.localScale = new Vector3(0.34f, length * 0.5f, 0.34f);

      var cut = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "LogCut", decor, wood);
      cut.transform.localPosition = position + new Vector3(length * 0.5f + 0.005f, 0.17f, 0f);
      cut.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
      cut.transform.localScale = new Vector3(0.3f, 0.01f, 0.3f);
    }

    private static void Stump(Transform decor, Vector3 position)
    {
      var bark = ArtLibrary.Stylized(new Color(0.45f, 0.3f, 0.2f), null, 0.2f);
      var wood = ArtLibrary.Stylized(new Color(0.78f, 0.6f, 0.4f), null, 0.2f);
      var trunk = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "Stump", decor, bark);
      trunk.transform.localPosition = position + new Vector3(0f, 0.2f, 0f);
      trunk.transform.localScale = new Vector3(0.5f, 0.2f, 0.5f);
      var top = ArtLibrary.CreatePrimitive(PrimitiveType.Cylinder, "StumpTop", decor, wood);
      top.transform.localPosition = position + new Vector3(0f, 0.405f, 0f);
      top.transform.localScale = new Vector3(0.42f, 0.01f, 0.42f);
    }
  }
}
