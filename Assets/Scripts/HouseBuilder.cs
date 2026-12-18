using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Domki do tła: chatka, wysoki dom, stodoła i kościółek. Dachy to prawdziwe pryzmaty
  /// (z okapem i trójkątnymi szczytami w kolorze ściany), a nie obrócone sześciany.
  /// Wszystkie "frontem" do kamery (−Z), bez kolizji.
  /// </summary>
  public static class HouseBuilder
  {
    public const int StyleCount = 4;

    private static readonly Color Trim = new(0.97f, 0.96f, 0.92f);
    private static readonly Color Glass = new(0.62f, 0.82f, 0.95f);
    private static readonly Color Stone = new(0.58f, 0.58f, 0.6f);

    public static Transform Create(Transform parent, int style, Color wall, Color roof, Color accent)
    {
      var house = new GameObject($"House_{style}").transform;
      house.SetParent(parent, false);

      switch (style)
      {
        case 1:
          BuildTall(house, wall, roof, accent);
          break;
        case 2:
          BuildBarn(house);
          break;
        case 3:
          BuildChurch(house, wall, roof);
          break;
        default:
          BuildCottage(house, wall, roof, accent);
          break;
      }

      return house;
    }

    // ---------------------------------------------------------------- style

    private static void BuildCottage(Transform house, Color wall, Color roof, Color accent)
    {
      Foundation(house, 3.2f, 2.5f);
      Box(house, "Wall", wall, new Vector3(0f, 1.0f, 0f), new Vector3(3f, 1.9f, 2.4f));
      Roof(house, roof, wall, 0f, 0f, 1.95f, 3f, 2.4f, 1.35f);
      Chimney(house, 0.85f, 2.45f, 0.2f);
      Door(house, 0f, accent, -1.2f);
      Window(house, -0.95f, 1.15f, -1.2f, accent, true);
      Window(house, 0.95f, 1.15f, -1.2f, accent, true);
    }

    private static void BuildTall(Transform house, Color wall, Color roof, Color accent)
    {
      Foundation(house, 2.8f, 2.5f);
      Box(house, "Wall", wall, new Vector3(0f, 1.85f, 0f), new Vector3(2.6f, 3.6f, 2.4f));
      Box(house, "Band", Trim, new Vector3(0f, 1.95f, -1.2f), new Vector3(2.7f, 0.12f, 0.1f));
      Roof(house, roof, wall, 0f, 0f, 3.65f, 2.6f, 2.4f, 1.5f);
      Chimney(house, -0.8f, 4.3f, 0.2f);
      Door(house, 0f, accent, -1.2f);
      Window(house, -0.8f, 1.2f, -1.2f, accent, false);
      Window(house, 0.8f, 1.2f, -1.2f, accent, false);
      Window(house, -0.8f, 2.8f, -1.2f, accent, true);
      Window(house, 0.8f, 2.8f, -1.2f, accent, true);

      // Balkonik nad drzwiami.
      Box(house, "Balcony", Trim, new Vector3(0f, 2.1f, -1.5f), new Vector3(1f, 0.08f, 0.6f));
      Box(house, "BalconyRail", accent, new Vector3(0f, 2.35f, -1.78f), new Vector3(1f, 0.3f, 0.05f));
    }

    private static void BuildBarn(Transform house)
    {
      var red = new Color(0.72f, 0.2f, 0.18f);
      var dark = new Color(0.36f, 0.14f, 0.12f);
      Foundation(house, 3.8f, 3.2f);
      Box(house, "Wall", red, new Vector3(0f, 1.25f, 0f), new Vector3(3.6f, 2.4f, 3.1f));
      Roof(house, dark, red, 0f, 0f, 2.45f, 3.6f, 3.1f, 1.6f);

      // Wrota z białymi krzyżami.
      Box(house, "Gate", Trim, new Vector3(0f, 0.95f, -1.57f), new Vector3(1.5f, 1.8f, 0.08f));
      Box(house, "GateGap", dark, new Vector3(0f, 0.95f, -1.6f), new Vector3(0.05f, 1.8f, 0.05f));
      for (var side = -1; side <= 1; side += 2)
      {
        var cx = side * 0.38f;
        Box(house, "Cross", red, new Vector3(cx, 0.95f, -1.62f), new Vector3(0.07f, 2.0f, 0.04f), Quaternion.Euler(0f, 0f, 38f));
        Box(house, "Cross", red, new Vector3(cx, 0.95f, -1.62f), new Vector3(0.07f, 2.0f, 0.04f), Quaternion.Euler(0f, 0f, -38f));
      }

      // Okienko na stryszku.
      Box(house, "Loft", Trim, new Vector3(0f, 2.9f, -1.58f), new Vector3(0.62f, 0.62f, 0.06f));
      Box(house, "LoftGlass", dark, new Vector3(0f, 2.9f, -1.62f), new Vector3(0.46f, 0.46f, 0.05f));
    }

    private static void BuildChurch(Transform house, Color wall, Color roof)
    {
      var stoneWall = Color.Lerp(wall, Color.white, 0.35f);
      Foundation(house, 3.4f, 3.2f);
      Box(house, "Nave", stoneWall, new Vector3(0.5f, 1.2f, 0.2f), new Vector3(2.4f, 2.3f, 2.8f));
      Roof(house, roof, stoneWall, 0.5f, 0.2f, 2.35f, 2.4f, 2.8f, 1.2f);

      // Wieża z iglicą.
      Box(house, "Tower", stoneWall, new Vector3(-1.1f, 2.2f, -0.2f), new Vector3(1.3f, 4.2f, 1.3f));
      Box(house, "BellOpening", new Color(0.25f, 0.2f, 0.25f), new Vector3(-1.1f, 3.5f, -0.88f), new Vector3(0.5f, 0.8f, 0.06f));
      var spire = new GameObject("Spire");
      spire.transform.SetParent(house, false);
      spire.transform.localPosition = new Vector3(-1.1f, 4.3f, -0.2f);
      spire.AddComponent<MeshFilter>().sharedMesh = Pyramid(1.5f, 2.3f);
      spire.AddComponent<MeshRenderer>().sharedMaterial = ArtLibrary.Stylized(roof, null, 0.3f);
      Box(house, "Cross1", new Color(0.95f, 0.85f, 0.4f), new Vector3(-1.1f, 6.95f, -0.2f), new Vector3(0.07f, 0.55f, 0.07f));
      Box(house, "Cross2", new Color(0.95f, 0.85f, 0.4f), new Vector3(-1.1f, 6.95f, -0.2f), new Vector3(0.35f, 0.07f, 0.07f));

      Door(house, 0.5f, new Color(0.45f, 0.28f, 0.2f), -1.2f);
      Window(house, -0.05f, 1.45f, -1.2f, new Color(0.45f, 0.28f, 0.2f), false);
      Window(house, 1.05f, 1.45f, -1.2f, new Color(0.45f, 0.28f, 0.2f), false);
    }

    // -------------------------------------------------------------- elementy

    private static void Foundation(Transform house, float width, float depth)
    {
      Box(house, "Foundation", Stone, new Vector3(0f, 0.08f, 0f), new Vector3(width, 0.16f, depth));
    }

    private const float RoofOverhangX = 0.38f;
    private const float RoofOverhangZ = 0.3f;
    private const float RoofThickness = 0.1f;

    /// <summary>
    /// Dach dwuspadowy osadzony na ścianach: połacie z okapem i grubością, szczyty (pięciokąty)
    /// leżą równo z frontem ściany i sięgają dokładnie pod połać, a kalenica zamyka górę.
    /// </summary>
    private static void Roof(Transform house, Color roofColor, Color gableColor, float x, float z, float baseY, float wallWidth, float wallDepth, float height)
    {
      var roofWidth = wallWidth + (RoofOverhangX * 2f);
      var roofLength = wallDepth + (RoofOverhangZ * 2f);

      var go = new GameObject("Roof");
      go.transform.SetParent(house, false);
      go.transform.localPosition = new Vector3(x, baseY, z);
      go.AddComponent<MeshFilter>().sharedMesh = RoofSlopes(roofWidth, height, roofLength);
      go.AddComponent<MeshRenderer>().sharedMaterial = ArtLibrary.Stylized(roofColor, null, 0.25f);

      var gables = new GameObject("Gables");
      gables.transform.SetParent(house, false);
      gables.transform.localPosition = new Vector3(x, baseY, z);
      gables.AddComponent<MeshFilter>().sharedMesh = Gables(wallWidth, wallDepth, roofWidth, height);
      gables.AddComponent<MeshRenderer>().sharedMaterial = ArtLibrary.Stylized(gableColor, null, 0.2f);

      Box(house, "Ridge", roofColor * 0.8f, new Vector3(x, baseY + height + 0.01f, z), new Vector3(0.14f, 0.1f, roofLength + 0.04f));
    }

    private static void Chimney(Transform house, float x, float y, float z)
    {
      Box(house, "Chimney", new Color(0.62f, 0.4f, 0.32f), new Vector3(x, y, z), new Vector3(0.42f, 1f, 0.42f));
      Box(house, "ChimneyCap", Stone, new Vector3(x, y + 0.52f, z), new Vector3(0.52f, 0.1f, 0.52f));
    }

    private static void Door(Transform house, float x, Color color, float frontZ)
    {
      Box(house, "DoorFrame", Trim, new Vector3(x, 0.62f, frontZ - 0.02f), new Vector3(0.76f, 1.2f, 0.06f));
      Box(house, "Door", color, new Vector3(x, 0.58f, frontZ - 0.06f), new Vector3(0.6f, 1.08f, 0.06f));
      Box(house, "Knob", new Color(0.95f, 0.8f, 0.3f), new Vector3(x + 0.18f, 0.56f, frontZ - 0.1f), new Vector3(0.07f, 0.07f, 0.05f));
      Box(house, "Step", Stone, new Vector3(x, 0.08f, frontZ - 0.25f), new Vector3(0.9f, 0.1f, 0.4f));
    }

    private static void Window(Transform house, float x, float y, float frontZ, Color shutter, bool flowerBox)
    {
      Box(house, "WindowFrame", Trim, new Vector3(x, y, frontZ - 0.02f), new Vector3(0.62f, 0.66f, 0.06f));
      Box(house, "Glass", Glass, new Vector3(x, y, frontZ - 0.06f), new Vector3(0.5f, 0.54f, 0.05f));
      Box(house, "MullionV", Trim, new Vector3(x, y, frontZ - 0.09f), new Vector3(0.05f, 0.54f, 0.03f));
      Box(house, "MullionH", Trim, new Vector3(x, y, frontZ - 0.09f), new Vector3(0.5f, 0.05f, 0.03f));
      Box(house, "ShutterL", shutter, new Vector3(x - 0.43f, y, frontZ - 0.04f), new Vector3(0.22f, 0.64f, 0.05f));
      Box(house, "ShutterR", shutter, new Vector3(x + 0.43f, y, frontZ - 0.04f), new Vector3(0.22f, 0.64f, 0.05f));

      if (flowerBox)
      {
        Box(house, "Planter", new Color(0.5f, 0.34f, 0.22f), new Vector3(x, y - 0.42f, frontZ - 0.16f), new Vector3(0.6f, 0.14f, 0.18f));
        for (var i = -1; i <= 1; i++)
        {
          var flower = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Flower", house, ArtLibrary.Stylized(i == 0 ? new Color(0.95f, 0.35f, 0.4f) : new Color(1f, 0.85f, 0.3f), null, 0.4f));
          flower.transform.localPosition = new Vector3(x + (i * 0.2f), y - 0.3f, frontZ - 0.16f);
          flower.transform.localScale = Vector3.one * 0.13f;
        }
      }
    }

    private static GameObject Box(Transform parent, string name, Color color, Vector3 position, Vector3 scale, Quaternion? rotation = null)
    {
      var go = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, name, parent, ArtLibrary.Stylized(color, null, 0.2f));
      go.transform.localPosition = position;
      go.transform.localScale = scale;
      if (rotation.HasValue)
      {
        go.transform.localRotation = rotation.Value;
      }

      return go;
    }

    // ------------------------------------------------------------------ siatki

    /// <summary>
    /// Dwie połacie dachu jako płyta o grubości <see cref="RoofThickness"/>: wierzch, spód
    /// oraz krawędzie czołowe i okapowe (nie ma szczelin widocznych z żadnej strony).
    /// </summary>
    private static Mesh RoofSlopes(float width, float height, float length)
    {
      var vertices = new List<Vector3>();
      var triangles = new List<int>();
      var w = width * 0.5f;
      var l = length * 0.5f;
      var down = new Vector3(0f, -RoofThickness, 0f);

      for (var side = -1f; side <= 1f; side += 2f)
      {
        var normal = new Vector3(side * height, w, 0f).normalized;
        var eaveF = new Vector3(side * w, 0f, -l);
        var eaveB = new Vector3(side * w, 0f, l);
        var ridgeF = new Vector3(0f, height, -l);
        var ridgeB = new Vector3(0f, height, l);

        Quad(vertices, triangles, eaveF, ridgeF, ridgeB, eaveB, normal);                                   // wierzch
        Quad(vertices, triangles, eaveF + down, ridgeF + down, ridgeB + down, eaveB + down, -normal);      // spód
        Quad(vertices, triangles, eaveF, ridgeF, ridgeF + down, eaveF + down, Vector3.back);               // czoło (przód)
        Quad(vertices, triangles, eaveB, ridgeB, ridgeB + down, eaveB + down, Vector3.forward);            // czoło (tył)
        Quad(vertices, triangles, eaveF, eaveB, eaveB + down, eaveF + down, new Vector3(side, 0f, 0f));    // krawędź okapu
      }

      return Build(vertices, triangles, "RoofSlopes");
    }

    /// <summary>
    /// Szczyty ścian (przód i tył) jako pięciokąt: podstawa = szerokość ściany, wierzch
    /// dopasowany do spodu połaci. Leżą w płaszczyźnie ściany, więc dach "przylega".
    /// </summary>
    private static Mesh Gables(float wallWidth, float wallDepth, float roofWidth, float height)
    {
      var vertices = new List<Vector3>();
      var triangles = new List<int>();
      var a = wallWidth * 0.5f;
      var slopeAtWall = height * (1f - (wallWidth / roofWidth));
      var shoulder = Mathf.Max(0.02f, slopeAtWall - RoofThickness);
      var apex = Mathf.Max(shoulder + 0.02f, height - RoofThickness);

      foreach (var sign in new[] { -1f, 1f })
      {
        var z = sign * ((wallDepth * 0.5f) + 0.006f);
        var facing = new Vector3(0f, 0f, sign);
        var bl = new Vector3(-a, 0f, z);
        var br = new Vector3(a, 0f, z);
        var sr = new Vector3(a, shoulder, z);
        var top = new Vector3(0f, apex, z);
        var sl = new Vector3(-a, shoulder, z);
        Tri(vertices, triangles, bl, br, sr, facing);
        Tri(vertices, triangles, bl, sr, sl, facing);
        Tri(vertices, triangles, sl, sr, top, facing);
      }

      return Build(vertices, triangles, "Gables");
    }

    private static Mesh Pyramid(float width, float height)
    {
      var vertices = new List<Vector3>();
      var triangles = new List<int>();
      var w = width * 0.5f;
      var apex = new Vector3(0f, height, 0f);
      var corners = new[] { new Vector3(-w, 0f, -w), new Vector3(w, 0f, -w), new Vector3(w, 0f, w), new Vector3(-w, 0f, w) };
      for (var i = 0; i < 4; i++)
      {
        var a = corners[i];
        var b = corners[(i + 1) % 4];
        var facing = ((a + b) * 0.5f) + (Vector3.up * w);
        Tri(vertices, triangles, a, b, apex, facing);
      }

      return Build(vertices, triangles, "Pyramid");
    }

    private static Mesh Build(List<Vector3> vertices, List<int> triangles, string name)
    {
      var mesh = new Mesh { name = name };
      mesh.SetVertices(vertices);
      mesh.SetTriangles(triangles, 0);
      mesh.RecalculateNormals();
      mesh.RecalculateBounds();
      return mesh;
    }

    private static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing)
    {
      Tri(v, t, a, b, c, facing);
      Tri(v, t, a, c, d, facing);
    }

    private static void Tri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
    {
      if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f)
      {
        (b, c) = (c, b);
      }

      var start = v.Count;
      v.Add(a);
      v.Add(b);
      v.Add(c);
      t.Add(start);
      t.Add(start + 1);
      t.Add(start + 2);
    }
  }
}
