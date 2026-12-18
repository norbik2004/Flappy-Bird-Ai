using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Proceduralne drzewa w jednolitym stylu low-poly (płaskie ściany): pień z gałęziami i korona
  /// z brył, których środki leżą na końcach gałęzi — korona zawsze styka się z pniem.
  /// Gatunek wynika z nazwy modelu: "cone" = iglak (stos stożków), reszta = drzewo liściaste.
  /// </summary>
  public static class TreeFactory
  {
    private static readonly Color Wood = new(0.45f, 0.3f, 0.2f);
    private static readonly Color WoodDark = new(0.36f, 0.25f, 0.18f);
    private static readonly Color LeafLight = new(0.34f, 0.66f, 0.3f);
    private static readonly Color LeafDark = new(0.2f, 0.5f, 0.28f);

    private sealed class Buffers
    {
      public readonly List<Vector3> V = new();
      public readonly List<Vector3> N = new();
      public readonly List<int> T = new();

      public void Tri(Vector3 a, Vector3 b, Vector3 c)
      {
        var normal = Vector3.Cross(b - a, c - a).normalized;
        var i = V.Count;
        V.Add(a); V.Add(b); V.Add(c);
        N.Add(normal); N.Add(normal); N.Add(normal);
        T.Add(i); T.Add(i + 1); T.Add(i + 2);
      }

      public Mesh ToMesh(string name) => TreeBuilder.Make(name, V, N, T);
    }

    public static GameObject Create(string species, Transform parent, Vector3 localPosition, Vector3 localScale, float yaw, bool bareInAutumn)
    {
      var conifer = species.Contains("cone");
      var dark = species.Contains("dark");
      var rng = new System.Random(species.GetHashCode() ^ (int)(localPosition.x * 1000f) ^ (int)(localPosition.z * 7000f));
      float R() => (float)rng.NextDouble();

      var trunk = new Buffers();
      var leaves = new Buffers();
      Vector3 crownCenter;
      Vector3 crownExtents;
      float trunkTop;

      if (conifer)
      {
        // Iglak: wysoki pień, stos czterech stożków. Gałęzie wystają spod korony (widoczne zimą).
        trunkTop = 1.45f;
        Pole(trunk, 0f, trunkTop, 0.095f, 0.03f);
        var baseY = new[] { 0.3f, 0.62f, 0.94f, 1.24f };
        var radius = new[] { 0.5f, 0.41f, 0.31f, 0.21f };
        for (var i = 0; i < 4; i++)
        {
          Cone(leaves, baseY[i], 0.55f, radius[i], R());
          Branch(trunk, new Vector3(0f, baseY[i] + 0.08f, 0f), radius[i] * 0.85f, R() * 6.28f, 0.1f);
          Branch(trunk, new Vector3(0f, baseY[i] + 0.1f, 0f), radius[i] * 0.85f, R() * 6.28f, 0.1f);
        }

        crownCenter = new Vector3(0f, 0.95f, 0f);
        crownExtents = new Vector3(0.5f, 0.75f, 0.5f);
      }
      else
      {
        // Drzewo liściaste: pień, 4 gałęzie, korona = duża bryła + mniejsze na końcach gałęzi.
        trunkTop = 0.85f;
        Pole(trunk, 0f, trunkTop, 0.12f, 0.055f);
        var blobs = new List<(Vector3 c, float r)> { (new Vector3(0f, 1.2f, 0f), 0.5f) };
        const int branches = 4;
        for (var i = 0; i < branches; i++)
        {
          var angle = ((i / (float)branches) + (R() * 0.15f)) * Mathf.PI * 2f;
          var reach = 0.34f + (R() * 0.08f);
          var start = new Vector3(0f, 0.55f + (R() * 0.2f), 0f);
          var end = new Vector3(Mathf.Cos(angle) * reach, 0.98f + (R() * 0.16f), Mathf.Sin(angle) * reach);
          var segment = new List<Vector3>();
          TreeBuilder.Segment(trunk.V, trunk.N, trunk.T, start, end, 0.05f, 0.025f);
          blobs.Add((end + new Vector3(0f, 0.1f, 0f), 0.27f + (R() * 0.07f)));
        }

        foreach (var (c, r) in blobs)
        {
          Blob(leaves, c, r, R);
        }

        crownCenter = new Vector3(0f, 1.15f, 0f);
        crownExtents = new Vector3(0.62f, 0.62f, 0.62f);
      }

      var root = new GameObject("Tree_" + species);
      root.transform.SetParent(parent, false);
      root.transform.localPosition = localPosition;
      root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
      root.transform.localScale = localScale;

      var wood = ArtLibrary.Stylized(dark ? WoodDark : Wood, null, 0.2f);
      var leafMaterial = ArtLibrary.Stylized(dark ? LeafDark : LeafLight, null, 0.25f);
      root.AddComponent<MeshFilter>().sharedMesh = trunk.ToMesh("TreeBuilderTrunk");
      root.AddComponent<MeshRenderer>().sharedMaterial = wood;

      var crown = new GameObject("Leaves");
      crown.transform.SetParent(root.transform, false);
      crown.AddComponent<MeshFilter>().sharedMesh = leaves.ToMesh("TreeBuilderLeaves");
      crown.AddComponent<MeshRenderer>().sharedMaterial = leafMaterial;

      SeasonalTree.Attach(root, crown, wood, crownCenter, crownExtents, trunkTop, bareInAutumn);
      return root;
    }

    /// <summary>Pień (stożkowa pryzma 6-boczna) z płaskimi ścianami.</summary>
    private static void Pole(Buffers b, float y0, float y1, float r0, float r1)
    {
      const int sides = 6;
      for (var i = 0; i < sides; i++)
      {
        var a0 = i / (float)sides * Mathf.PI * 2f;
        var a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
        var p0 = new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
        var p1 = new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
        var q0 = new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
        var q1 = new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
        b.Tri(p0, q0, p1);
        b.Tri(p1, q0, q1);
      }
    }

    private static void Branch(Buffers b, Vector3 from, float length, float angle, float rise)
    {
      var end = from + new Vector3(Mathf.Cos(angle) * length, rise, Mathf.Sin(angle) * length);
      TreeBuilder.Segment(b.V, b.N, b.T, from, end, 0.035f, 0.012f);
    }

    private static void Cone(Buffers b, float y, float height, float radius, float jitter)
    {
      const int sides = 7;
      var tip = new Vector3(0f, y + height, 0f);
      var center = new Vector3(0f, y, 0f);
      for (var i = 0; i < sides; i++)
      {
        var a0 = (i / (float)sides * Mathf.PI * 2f) + (jitter * 0.4f);
        var a1 = ((i + 1) / (float)sides * Mathf.PI * 2f) + (jitter * 0.4f);
        var p0 = new Vector3(Mathf.Cos(a0) * radius, y, Mathf.Sin(a0) * radius);
        var p1 = new Vector3(Mathf.Cos(a1) * radius, y, Mathf.Sin(a1) * radius);
        b.Tri(p0, tip, p1);
        b.Tri(p0, p1, center);
      }
    }

    /// <summary>Niska rozdzielczość: ikosaedr z lekko zaburzonymi wierzchołkami, spłaszczony w pionie.</summary>
    private static void Blob(Buffers b, Vector3 center, float radius, System.Func<float> rnd)
    {
      var t = (1f + Mathf.Sqrt(5f)) / 2f;
      var verts = new[]
      {
        new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
        new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
        new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
      };
      for (var i = 0; i < verts.Length; i++)
      {
        verts[i] = center + Vector3.Scale(verts[i].normalized * radius * (0.9f + (rnd() * 0.2f)), new Vector3(1f, 0.88f, 1f));
      }

      int[] f =
      {
        0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
        1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
        3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
        4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
      };
      for (var i = 0; i < f.Length; i += 3)
      {
        // Zwrot ścian: na zewnątrz od środka bryły.
        var a = verts[f[i]];
        var bb = verts[f[i + 1]];
        var c = verts[f[i + 2]];
        if (Vector3.Dot(Vector3.Cross(bb - a, c - a), ((a + bb + c) / 3f) - center) < 0f)
        {
          b.Tri(a, c, bb);
        }
        else
        {
          b.Tri(a, bb, c);
        }
      }
    }
  }
}
