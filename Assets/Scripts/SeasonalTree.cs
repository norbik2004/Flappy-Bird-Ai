using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Drzewo reagujące na porę roku:
  ///  • lato — pełna korona z owocami,
  ///  • jesień — liście żółkną, część drzew (losowo) zrzuca je i zostaje z gałęziami,
  ///  • zima — wszystkim drzewom opadają liście (zostaje korona z gałęzi, bez liści),
  ///  • wiosna — liście wracają, drzewa kwitną.
  /// Pień zostaje zawsze; liście, gałęzie, kwiaty i owoce to osobne obiekty przełączane z losowym
  /// opóźnieniem, żeby drzewa nie zmieniały się równocześnie.
  /// </summary>
  public sealed class SeasonalTree : MonoBehaviour
  {
    private static Material _blossomMaterial;
    private static Material _fruitMaterial;

    private GameObject _leaves;
    private GameObject _branches;
    private GameObject _fruit;
    private GameObject _blossom;
    private bool _bareInAutumn;
    private bool _bearsFruit;

    /// <summary>Tylko część drzew (ok. 30%) rodzi owoce.</summary>
    private const float FruitTreeChance = 0.3f;

    public static SeasonalTree Attach(
      GameObject root,
      GameObject leaves,
      Material wood,
      Vector3 crownCenter,
      Vector3 crownExtents,
      float trunkTop,
      bool bareInAutumn)
    {
      var tree = root.AddComponent<SeasonalTree>();
      tree._leaves = leaves;
      tree._bearsFruit = Random.value < FruitTreeChance;
      tree._bareInAutumn = bareInAutumn;

      var origin = new Vector3(crownCenter.x, Mathf.Min(trunkTop, crownCenter.y), crownCenter.z);

      // Rdzeń pnia sięga w głąb korony, więc korona zawsze styka się z pniem (nie "lewituje").
      var coreSize = Mathf.Max(crownExtents.x, crownExtents.z);
      tree.MakeChild("TrunkCore", TreeBuilder.Core(new Vector3(crownCenter.x, trunkTop * 0.7f, crownCenter.z), new Vector3(crownCenter.x, crownCenter.y, crownCenter.z), coreSize * 0.13f), wood).SetActive(true);
      tree._branches = tree.MakeChild("Branches", TreeBuilder.Branches(origin, crownCenter, crownExtents), wood);

      // Owoce i kwiaty siadają na prawdziwej powierzchni liści (siatka korony), a nie na przybliżonej elipsoidzie.
      var leafFilter = leaves.GetComponent<MeshFilter>();
      var crownMesh = leafFilter != null ? leafFilter.sharedMesh : null;
      var crownMatrix = Matrix4x4.TRS(leaves.transform.localPosition, leaves.transform.localRotation, leaves.transform.localScale);
      tree._fruit = tree.MakeChild("Fruit", TreeBuilder.Blobs(crownMesh, crownMatrix, 10, 0.12f, crownExtents), FruitMaterial());
      tree._blossom = tree.MakeChild("Blossom", TreeBuilder.Blobs(crownMesh, crownMatrix, 34, 0.085f, crownExtents), BlossomMaterial());
      return tree;
    }

    private GameObject MakeChild(string childName, Mesh mesh, Material material)
    {
      var go = new GameObject(childName);
      go.transform.SetParent(transform, false);
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      go.AddComponent<MeshRenderer>().sharedMaterial = material;
      go.SetActive(false);
      return go;
    }

    private static Material BlossomMaterial() =>
      _blossomMaterial != null ? _blossomMaterial : (_blossomMaterial = ArtLibrary.StylizedFixed(new Color(1f, 0.74f, 0.84f), null, 0.3f));

    private static Material FruitMaterial() =>
      _fruitMaterial != null ? _fruitMaterial : (_fruitMaterial = ArtLibrary.StylizedFixed(new Color(0.9f, 0.16f, 0.12f), null, 0.5f));

    private Season _target = Season.Summer;
    private float _applyAt = -1f;
    private bool _initialised;

    private void Start()
    {
      Apply(Season.Summer);
    }

    /// <summary>
    /// Pora roku jest odpytywana co klatkę (zamiast zdarzenia), więc żadne drzewo nie ominie zmiany.
    /// Każde drzewo przełącza się po własnym losowym opóźnieniu.
    /// </summary>
    private void Update()
    {
      var seasons = SeasonController.Instance;
      if (seasons == null)
      {
        return;
      }

      if (!_initialised)
      {
        _initialised = true;
        _target = seasons.Current;
        Apply(_target);
        return;
      }

      if (seasons.Current != _target)
      {
        _target = seasons.Current;
        _applyAt = Time.time + Random.Range(0.3f, 2.6f);
      }

      if (_applyAt >= 0f && Time.time >= _applyAt)
      {
        _applyAt = -1f;
        Apply(_target);
      }
    }

    private void OnDestroy()
    {

      foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
      {
        // Siatki gałęzi/kwiatów/owoców są własne drzewa; siatki modeli współdzielone — nie ruszamy.
        if (filter.sharedMesh != null && filter.sharedMesh.name.StartsWith("TreeBuilder"))
        {
          Destroy(filter.sharedMesh);
        }
      }
    }

    private void Apply(Season season)
    {
      var leafy = season switch
      {
        Season.Winter => false,
        Season.Autumn => !_bareInAutumn,
        _ => true,
      };

      _leaves.SetActive(leafy);
      _branches.SetActive(!leafy);
      _fruit.SetActive(_bearsFruit && leafy && season == Season.Summer);
      _blossom.SetActive(leafy && season == Season.Spring);
    }
  }

  /// <summary>Proceduralne siatki drzew: gałęzie (stożkowe pryzmy) oraz kuleczki kwiatów/owoców na koronie.</summary>
  internal static class TreeBuilder
  {
    private const int Sides = 5;

    /// <summary>Prosty rdzeń pnia wchodzący w koronę.</summary>
    public static Mesh Core(Vector3 from, Vector3 to, float radius)
    {
      var vertices = new List<Vector3>();
      var normals = new List<Vector3>();
      var triangles = new List<int>();
      Segment(vertices, normals, triangles, from, to, radius, radius * 0.7f);
      return Make("TreeBuilderCore", vertices, normals, triangles);
    }

    public static Mesh Branches(Vector3 origin, Vector3 center, Vector3 extents)
    {
      var rng = new System.Random((int)(origin.x * 977f + center.y * 131f + extents.x * 7919f) ^ 0x5bd1e995);
      float R() => (float)rng.NextDouble();

      var size = Mathf.Max(extents.x, extents.z);
      var vertices = new List<Vector3>();
      var normals = new List<Vector3>();
      var triangles = new List<int>();

      // Pień przedłużony do środka korony.
      var top = center + new Vector3(0f, extents.y * 0.55f, 0f);
      Segment(vertices, normals, triangles, origin, top, size * 0.15f, size * 0.05f);

      var mains = 5;
      for (var i = 0; i < mains; i++)
      {
        var angle = ((i / (float)mains) + (R() * 0.12f)) * Mathf.PI * 2f;
        var reach = 0.62f + (R() * 0.32f);
        var height = Mathf.Lerp(-0.1f, 0.85f, R());
        var from = Vector3.Lerp(origin, center, 0.35f + (R() * 0.3f));
        var end = center + new Vector3(Mathf.Cos(angle) * extents.x * reach, extents.y * height, Mathf.Sin(angle) * extents.z * reach);
        var mid = Vector3.Lerp(from, end, 0.55f) + new Vector3((R() - 0.5f) * size * 0.2f, size * 0.12f, (R() - 0.5f) * size * 0.2f);
        Segment(vertices, normals, triangles, from, mid, size * 0.085f, size * 0.055f);
        Segment(vertices, normals, triangles, mid, end, size * 0.055f, size * 0.02f);

        // Dwie wtórne gałązki z każdej gałęzi.
        for (var t = 0; t < 2; t++)
        {
          var twigFrom = Vector3.Lerp(mid, end, 0.15f + (R() * 0.4f));
          var spin = angle + ((t == 0 ? -1f : 1f) * (0.5f + R() * 0.6f));
          var twigEnd = center + new Vector3(Mathf.Cos(spin) * extents.x * Mathf.Min(0.98f, reach + 0.2f), extents.y * Mathf.Clamp(height + (R() * 0.5f), -0.3f, 1f), Mathf.Sin(spin) * extents.z * Mathf.Min(0.98f, reach + 0.2f));
          Segment(vertices, normals, triangles, twigFrom, twigEnd, size * 0.04f, size * 0.012f);
        }
      }

      return Make("TreeBuilderBranches", vertices, normals, triangles);
    }

    /// <summary>
    /// Małe romby (kwiaty, owoce) rozsiane po powierzchni siatki korony: losowe trójkąty (ważone polem),
    /// z pominięciem spodu korony, każdy punkt lekko wpuszczony w liście wzdłuż normalnej.
    /// </summary>
    public static Mesh Blobs(Mesh crown, Matrix4x4 toTree, int count, float relativeSize, Vector3 extents)
    {
      var rng = new System.Random(count * 7919 + (crown != null ? crown.vertexCount : 0));
      float R() => (float)rng.NextDouble();

      var size = Mathf.Max(extents.x, extents.z) * relativeSize;
      var vertices = new List<Vector3>();
      var normals = new List<Vector3>();
      var triangles = new List<int>();
      if (crown == null || !crown.isReadable)
      {
        return Make("TreeBuilderBlobs", vertices, normals, triangles);
      }

      var meshVertices = crown.vertices;
      var meshTriangles = crown.triangles;
      var meshNormals = crown.normals;
      var candidates = new List<int>();
      var cumulative = new List<float>();
      var total = 0f;
      for (var i = 0; i + 2 < meshTriangles.Length; i += 3)
      {
        var a = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[i]]);
        var b = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[i + 1]]);
        var c = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[i + 2]]);
        var cross = OutwardCross(a, b, c, meshNormals, meshTriangles, i, toTree);
        var area = cross.magnitude * 0.5f;
        if (area < 1e-6f || (cross.normalized.y < -0.35f))
        {
          continue;
        }

        total += area;
        candidates.Add(i);
        cumulative.Add(total);
      }

      if (candidates.Count == 0)
      {
        return Make("TreeBuilderBlobs", vertices, normals, triangles);
      }

      for (var n = 0; n < count; n++)
      {
        var pick = R() * total;
        var index = cumulative.BinarySearch(pick);
        if (index < 0)
        {
          index = ~index;
        }

        index = Mathf.Min(index, candidates.Count - 1);
        var t = candidates[index];
        var a = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[t]]);
        var b = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[t + 1]]);
        var c = toTree.MultiplyPoint3x4(meshVertices[meshTriangles[t + 2]]);
        var u = R();
        var v = R();
        if (u + v > 1f)
        {
          u = 1f - u;
          v = 1f - v;
        }

        var point = a + ((b - a) * u) + ((c - a) * v);
        var normal = OutwardCross(a, b, c, meshNormals, meshTriangles, t, toTree).normalized;
        Octahedron(vertices, normals, triangles, point + (normal * size * 0.25f), size * (0.8f + (R() * 0.5f)));
      }

      return Make("TreeBuilderBlobs", vertices, normals, triangles);
    }

    /// <summary>Iloczyn wektorowy ściany zwrócony na zewnątrz (zgodnie z normalnymi wierzchołków, niezależnie od zwrotu trójkąta).</summary>
    private static Vector3 OutwardCross(Vector3 a, Vector3 b, Vector3 c, Vector3[] normals, int[] triangles, int t, Matrix4x4 toTree)
    {
      var cross = Vector3.Cross(b - a, c - a);
      if (normals != null && normals.Length > triangles[t + 2])
      {
        var average = normals[triangles[t]] + normals[triangles[t + 1]] + normals[triangles[t + 2]];
        if (Vector3.Dot(cross, toTree.MultiplyVector(average)) < 0f)
        {
          cross = -cross;
        }
      }

      return cross;
    }

    internal static Mesh Make(string name, List<Vector3> vertices, List<Vector3> normals, List<int> triangles)
    {
      var mesh = new Mesh { name = name };
      mesh.SetVertices(vertices);
      mesh.SetNormals(normals);
      mesh.SetTriangles(triangles, 0);
      mesh.RecalculateBounds();
      return mesh;
    }

    private static void Octahedron(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 c, float r)
    {
      var b = v.Count;
      var dirs = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
      foreach (var d in dirs)
      {
        v.Add(c + (d * r));
        n.Add(d);
      }

      // Ściany: (±x, ±y, ±z).
      int[] xs = { 0, 1 }, ys = { 2, 3 }, zs = { 4, 5 };
      foreach (var x in xs)
      {
        foreach (var y in ys)
        {
          foreach (var z in zs)
          {
            var odd = ((x == 1 ? 1 : 0) + (y == 3 ? 1 : 0) + (z == 5 ? 1 : 0)) % 2 == 1;
            if (odd)
            {
              t.Add(b + x); t.Add(b + z); t.Add(b + y);
            }
            else
            {
              t.Add(b + x); t.Add(b + y); t.Add(b + z);
            }
          }
        }
      }
    }

    /// <summary>Stożkowa pryzma o 5 bokach od <paramref name="a"/> (promień r0) do <paramref name="b"/> (promień r1).</summary>
    internal static void Segment(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, float r0, float r1)
    {
      var axis = b - a;
      if (axis.sqrMagnitude < 1e-8f)
      {
        return;
      }

      axis.Normalize();
      var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
      var up = Vector3.Cross(axis, side);
      var start = v.Count;
      for (var ring = 0; ring < 2; ring++)
      {
        var center = ring == 0 ? a : b;
        var radius = ring == 0 ? r0 : r1;
        for (var i = 0; i < Sides; i++)
        {
          var angle = i / (float)Sides * Mathf.PI * 2f;
          var normal = (side * Mathf.Cos(angle)) + (up * Mathf.Sin(angle));
          v.Add(center + (normal * radius));
          n.Add(normal);
        }
      }

      for (var i = 0; i < Sides; i++)
      {
        var i2 = (i + 1) % Sides;
        t.Add(start + i); t.Add(start + Sides + i); t.Add(start + i2);
        t.Add(start + i2); t.Add(start + Sides + i); t.Add(start + Sides + i2);
      }
    }
  }
}
