using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Proceduralne skrzydło ptaka z pojedynczych piór. Dwa segmenty na zawiasach:
  /// ramię (pokrywy + lotki drugiego rzędu) i "dłoń" (wachlarz sześciu lotek pierwszego rzędu),
  /// dzięki czemu końcówka skrzydła porusza się z opóźnieniem jak prawdziwe skrzydło.
  /// </summary>
  public static class WingBuilder
  {
    public sealed class Wing
    {
      public Transform Root;   // zawias przy barku
      public Transform Outer;  // zawias "nadgarstka"
      public float Side;       // -1 lewe, +1 prawe
      public Vector3 Shoulder; // pozycja zawiasu w locie
    }

    // Pokrywy (mięsisty przód skrzydła) w płaszczyźnie XZ: x = od tułowia na zewnątrz, z = do przodu.
    private static readonly Vector2[] ArmOutline =
    {
      new(0f, 0.06f), new(0.05f, 0.105f), new(0.12f, 0.115f), new(0.2f, 0.085f),
      new(0.215f, 0.01f), new(0.2f, -0.035f), new(0.1f, -0.04f), new(0f, -0.035f),
    };

    private static readonly Vector2[] HandOutline =
    {
      new(0f, 0.08f), new(0.08f, 0.085f), new(0.16f, 0.055f), new(0.2f, 0.005f),
      new(0.14f, -0.035f), new(0.06f, -0.04f), new(0f, -0.035f),
    };

    private const float ArmLength = 0.2f;

    private struct Feather
    {
      public Vector2 Origin; // punkt zaczepienia (x, z) w segmencie
      public float Angle;    // 0 = na zewnątrz, 90 = do tyłu
      public float Length;
      public float Width;
    }

    // Lotki drugiego rzędu: wzdłuż tylnej krawędzi ramienia, skierowane do tyłu.
    private static readonly Feather[] Secondaries =
    {
      new() { Origin = new Vector2(0.02f, -0.03f), Angle = 96f, Length = 0.17f, Width = 0.052f },
      new() { Origin = new Vector2(0.06f, -0.035f), Angle = 90f, Length = 0.18f, Width = 0.054f },
      new() { Origin = new Vector2(0.10f, -0.035f), Angle = 84f, Length = 0.18f, Width = 0.054f },
      new() { Origin = new Vector2(0.14f, -0.03f), Angle = 78f, Length = 0.17f, Width = 0.052f },
      new() { Origin = new Vector2(0.18f, -0.02f), Angle = 70f, Length = 0.16f, Width = 0.05f },
    };

    // Lotki pierwszego rzędu: wachlarz od nadgarstka, najdłuższa na zewnątrz.
    private static readonly Feather[] Primaries =
    {
      new() { Origin = new Vector2(0.02f, 0.06f), Angle = 4f, Length = 0.34f, Width = 0.05f },
      new() { Origin = new Vector2(0.02f, 0.045f), Angle = 17f, Length = 0.33f, Width = 0.052f },
      new() { Origin = new Vector2(0.02f, 0.025f), Angle = 30f, Length = 0.31f, Width = 0.054f },
      new() { Origin = new Vector2(0.02f, 0.005f), Angle = 44f, Length = 0.28f, Width = 0.054f },
      new() { Origin = new Vector2(0.02f, -0.015f), Angle = 58f, Length = 0.25f, Width = 0.052f },
      new() { Origin = new Vector2(0.02f, -0.03f), Angle = 72f, Length = 0.21f, Width = 0.05f },
    };

    public static Wing Create(Transform model, float side, Vector3 shoulder, Color innerColor, Color outerColor, float scale = 1f)
    {
      var root = new GameObject(side < 0f ? "WingLeft" : "WingRight").transform;
      root.SetParent(model, false);
      root.localPosition = new Vector3(side * shoulder.x, shoulder.y, shoulder.z);
      root.localScale = Vector3.one * scale;

      // Ramię: pokrywy + lotki drugiego rzędu.
      CreatePatch(root, "Coverts", ArmOutline, side, ArtLibrary.StylizedFixed(Color.Lerp(innerColor, Color.white, 0.12f), null, 0.4f));
      CreateFeathers(root, Secondaries, side, innerColor, 0.03f);

      // Dłoń: zawias na końcu ramienia.
      var outer = new GameObject("Wrist").transform;
      outer.SetParent(root, false);
      outer.localPosition = new Vector3(side * ArmLength, 0f, 0f);
      CreatePatch(outer, "HandCoverts", HandOutline, side, ArtLibrary.StylizedFixed(Color.Lerp(outerColor, Color.white, 0.1f), null, 0.4f));
      CreateFeathers(outer, Primaries, side, outerColor, -0.002f);

      return new Wing { Root = root, Outer = outer, Side = side, Shoulder = root.localPosition };
    }

    private static void CreateFeathers(Transform parent, Feather[] feathers, float side, Color color, float yStep)
    {
      var light = ArtLibrary.StylizedFixed(Color.Lerp(color, Color.white, 0.1f), null, 0.4f);
      var dark = ArtLibrary.StylizedFixed(color * 0.86f, null, 0.4f);

      for (var i = 0; i < feathers.Length; i++)
      {
        var f = feathers[i];
        var go = new GameObject($"Feather_{i}");
        go.transform.SetParent(parent, false);
        // Lekkie piętrowanie w osi Y, żeby sąsiednie pióra się nie "bijały" w głębi.
        go.transform.localPosition = new Vector3(side * f.Origin.x, i * yStep, f.Origin.y);
        go.transform.localRotation = Quaternion.Euler(0f, side * f.Angle, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = BuildFeather(f.Length, f.Width, side);
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = i % 2 == 0 ? light : dark;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      }
    }

    private static void CreatePatch(Transform parent, string name, Vector2[] outline, float side, Material material)
    {
      var go = new GameObject(name);
      go.transform.SetParent(parent, false);
      go.AddComponent<MeshFilter>().sharedMesh = BuildPatch(outline, side, name);
      var renderer = go.AddComponent<MeshRenderer>();
      renderer.sharedMaterial = material;
      renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>
    /// Pojedyncze pióro: wąski liść w osi wskazanej strony (±X), wygięty ku dołowi na końcu.
    /// Szerokość rośnie do ~35% długości, potem zwęża się do zaokrąglonego czubka.
    /// </summary>
    private static Mesh BuildFeather(float length, float width, float side)
    {
      const int stations = 9;
      const float thickness = 0.012f;
      var vertices = new List<Vector3>();
      var triangles = new List<int>();

      var left = new Vector3[stations];
      var right = new Vector3[stations];
      var center = new Vector3[stations];
      for (var i = 0; i < stations; i++)
      {
        var t = i / (float)(stations - 1);
        var w = width * 0.5f * Profile(t);
        var droop = -0.035f * t * t;
        center[i] = new Vector3(side * t * length, droop, 0f);
        left[i] = center[i] + new Vector3(0f, 0f, w);
        right[i] = center[i] + new Vector3(0f, 0f, -w);
      }

      var h = thickness * 0.5f;
      for (var i = 0; i < stations - 1; i++)
      {
        // Góra.
        AddTri(vertices, triangles, left[i] + (Vector3.up * h), right[i] + (Vector3.up * h), left[i + 1] + (Vector3.up * h), Vector3.up);
        AddTri(vertices, triangles, right[i] + (Vector3.up * h), right[i + 1] + (Vector3.up * h), left[i + 1] + (Vector3.up * h), Vector3.up);
        // Dół.
        AddTri(vertices, triangles, left[i] - (Vector3.up * h), right[i] - (Vector3.up * h), left[i + 1] - (Vector3.up * h), Vector3.down);
        AddTri(vertices, triangles, right[i] - (Vector3.up * h), right[i + 1] - (Vector3.up * h), left[i + 1] - (Vector3.up * h), Vector3.down);
      }

      var mesh = new Mesh { name = "Feather" };
      mesh.SetVertices(vertices);
      mesh.SetTriangles(triangles, 0);
      mesh.RecalculateNormals();
      mesh.RecalculateBounds();
      return mesh;
    }

    /// <summary>Profil szerokości pióra (0..1): szybki wzrost, szerokie "ramiona", zaokrąglony czubek.</summary>
    private static float Profile(float t)
    {
      if (t < 0.35f)
      {
        return Mathf.Lerp(0.55f, 1f, Mathf.Sin(t / 0.35f * Mathf.PI * 0.5f));
      }

      var u = (t - 0.35f) / 0.65f;
      return Mathf.Sqrt(Mathf.Max(0f, 1f - (u * u * u)));
    }

    /// <summary>Gruba płaska bryła z obrysu (pokrywy): góra i dół z wypukłością + boki.</summary>
    private static Mesh BuildPatch(Vector2[] outline, float side, string name)
    {
      var vertices = new List<Vector3>();
      var triangles = new List<int>();
      const float half = 0.018f;

      var center = Vector2.zero;
      foreach (var p in outline)
      {
        center += p;
      }

      center /= outline.Length;

      Vector3 P(Vector2 p, float y) => new(side * p.x, y, p.y);

      for (var i = 0; i < outline.Length; i++)
      {
        var a = outline[i];
        var b = outline[(i + 1) % outline.Length];
        AddTri(vertices, triangles, P(center, half * 1.8f), P(a, half * 0.7f), P(b, half * 0.7f), Vector3.up);
        AddTri(vertices, triangles, P(center, -half * 1.5f), P(a, -half * 0.7f), P(b, -half * 0.7f), Vector3.down);

        var outward = new Vector3(side * (b.y - a.y), 0f, -(b.x - a.x));
        AddTri(vertices, triangles, P(a, half * 0.7f), P(b, half * 0.7f), P(b, -half * 0.7f), outward);
        AddTri(vertices, triangles, P(a, half * 0.7f), P(b, -half * 0.7f), P(a, -half * 0.7f), outward);
      }

      var mesh = new Mesh { name = $"Wing_{name}" };
      mesh.SetVertices(vertices);
      mesh.SetTriangles(triangles, 0);
      mesh.RecalculateNormals();
      mesh.RecalculateBounds();
      return mesh;
    }

    /// <summary>Dodaje trójkąt z nawinięciem tak, by jego przód patrzył w stronę <paramref name="facing"/>.</summary>
    private static void AddTri(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 facing)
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
