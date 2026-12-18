using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Ładuje modele 3D zapisane jako JSON (Resources/FlappyArt/Meshes),
  /// wygenerowane skryptem Tools/convert_models.py z plików GLB/OBJ.
  /// </summary>
  public static class MeshLibrary
  {
    private const string MeshFolder = "FlappyArt/Meshes/";

#pragma warning disable 0649 // pola wypełnia JsonUtility
    [Serializable]
    private sealed class MeshJson
    {
      public string name;
      public float[] positions;
      public float[] normals;
      public float[] uvs;
      public SubMeshJson[] submeshes;
    }

    [Serializable]
    private sealed class SubMeshJson
    {
      public string material;
      public float[] color;
      public string texture;
      public int[] indices;
    }
#pragma warning restore 0649

    public sealed class Model
    {
      /// <summary>Drzewa: siatka pnia (bez liści) i osobna siatka liści; null, gdy model nie ma liści.</summary>
      public Mesh TrunkMesh;
      public Material[] TrunkMaterials;
      public Mesh LeafMesh;
      public Material[] LeafMaterials;
      public Vector3 CrownCenter;
      public Vector3 CrownExtents;
      public float TrunkTop;
      public Mesh Mesh;
      public Material[] Materials;
      public string[] MaterialNames;
    }

    private static readonly Dictionary<string, Model> Cache = new();

    public static Model Load(string name)
    {
      if (Cache.TryGetValue(name, out var cached))
      {
        return cached;
      }

      Model model = null;
      var asset = Resources.Load<TextAsset>(MeshFolder + name);
      if (asset == null)
      {
        Debug.LogWarning($"[FlappyBird] Brak modelu {MeshFolder}{name}.json");
      }
      else
      {
        try
        {
          model = Build(JsonUtility.FromJson<MeshJson>(asset.text));
        }
        catch (Exception e)
        {
          Debug.LogWarning($"[FlappyBird] Nie udało się wczytać modelu {name}: {e.Message}");
        }
      }

      Cache[name] = model;
      return model;
    }

    /// <summary>
    /// Tworzy obiekt z modelem. Materiały można podmienić przez <paramref name="materialOverride"/>
    /// (nazwa materiału z pliku -> materiał).
    /// </summary>
    public static GameObject Spawn(
      string name,
      Transform parent,
      Vector3 localPosition,
      Vector3 localScale,
      float yaw = 0f,
      Func<string, Material, Material> materialOverride = null)
    {
      var model = Load(name);
      if (model == null)
      {
        return null;
      }

      var go = new GameObject(name);
      go.transform.SetParent(parent, false);
      go.transform.localPosition = localPosition;
      go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
      go.transform.localScale = localScale;
      go.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
      var renderer = go.AddComponent<MeshRenderer>();
      renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

      if (materialOverride == null)
      {
        renderer.sharedMaterials = model.Materials;
      }
      else
      {
        var materials = new Material[model.Materials.Length];
        for (var i = 0; i < materials.Length; i++)
        {
          materials[i] = materialOverride(model.MaterialNames[i], model.Materials[i]) ?? model.Materials[i];
        }

        renderer.sharedMaterials = materials;
      }

      return go;
    }

    private static readonly Dictionary<string, Texture2D> Textures = new();

    private static Texture2D LoadTexture(string path)
    {
      if (string.IsNullOrEmpty(path))
      {
        return null;
      }

      if (!Textures.TryGetValue(path, out var texture))
      {
        texture = Resources.Load<Texture2D>(path);
        if (texture == null)
        {
          Debug.LogWarning($"[FlappyBird] Brak tekstury {path}");
        }

        Textures[path] = texture;
      }

      return texture;
    }

    private static Model Build(MeshJson data)
    {
      var vertexCount = data.positions.Length / 3;
      var vertices = new Vector3[vertexCount];
      var normals = new Vector3[vertexCount];
      var uvs = new Vector2[vertexCount];
      var hasNormals = data.normals != null && data.normals.Length == data.positions.Length;
      var hasUvs = data.uvs != null && data.uvs.Length == vertexCount * 2;

      for (var i = 0; i < vertexCount; i++)
      {
        vertices[i] = new Vector3(data.positions[i * 3], data.positions[i * 3 + 1], data.positions[i * 3 + 2]);
        if (hasNormals)
        {
          normals[i] = new Vector3(data.normals[i * 3], data.normals[i * 3 + 1], data.normals[i * 3 + 2]);
        }

        if (hasUvs)
        {
          uvs[i] = new Vector2(data.uvs[i * 2], data.uvs[i * 2 + 1]);
        }
      }

      var mesh = new Mesh { name = data.name };
      if (vertexCount > 65535)
      {
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
      }

      mesh.vertices = vertices;
      mesh.uv = uvs;
      mesh.subMeshCount = data.submeshes.Length;

      var materials = new Material[data.submeshes.Length];
      var names = new string[data.submeshes.Length];
      for (var s = 0; s < data.submeshes.Length; s++)
      {
        var sub = data.submeshes[s];
        mesh.SetTriangles(sub.indices, s);
        names[s] = sub.material;

        var c = sub.color != null && sub.color.Length >= 3
          ? new Color(sub.color[0], sub.color[1], sub.color[2], 1f)
          : Color.white;
        var texture = LoadTexture(sub.texture);
        materials[s] = texture != null
          ? ArtLibrary.Stylized(Color.white, texture, 0.15f)
          : ArtLibrary.Stylized(c, null, 0.2f);
      }

      if (hasNormals)
      {
        mesh.normals = normals;
      }
      else
      {
        mesh.RecalculateNormals();
      }

      mesh.RecalculateBounds();
      var result = new Model { Mesh = mesh, Materials = materials, MaterialNames = names };
      BuildSplit(result, data, vertices, normals, uvs, hasNormals);
      return result;
    }

    /// <summary>Dla drzew: dzieli model na pień i liście (podsiatki "leafs*"), liczy rozmiar korony.</summary>
    private static void BuildSplit(Model model, MeshJson data, Vector3[] vertices, Vector3[] normals, Vector2[] uvs, bool hasNormals)
    {
      var trunk = new List<int>();
      var leaves = new List<int>();
      for (var i = 0; i < data.submeshes.Length; i++)
      {
        var material = data.submeshes[i].material ?? string.Empty;
        (material.StartsWith("leafs", StringComparison.OrdinalIgnoreCase) ? leaves : trunk).Add(i);
      }

      if (trunk.Count == 0 || leaves.Count == 0)
      {
        return;
      }

      model.TrunkMesh = Subset(model, data, trunk, vertices, normals, uvs, hasNormals, "_trunk", out model.TrunkMaterials);
      model.LeafMesh = Subset(model, data, leaves, vertices, normals, uvs, hasNormals, "_leaves", out model.LeafMaterials);
      var bounds = model.LeafMesh.bounds;
      model.CrownCenter = bounds.center;
      model.CrownExtents = bounds.extents;
      model.TrunkTop = model.TrunkMesh.bounds.max.y;
    }

    private static Mesh Subset(Model model, MeshJson data, List<int> keep, Vector3[] vertices, Vector3[] normals, Vector2[] uvs, bool hasNormals, string suffix, out Material[] materials)
    {
      var mesh = new Mesh { name = data.name + suffix, indexFormat = model.Mesh.indexFormat };
      mesh.vertices = vertices;
      mesh.uv = uvs;
      mesh.subMeshCount = keep.Count;
      materials = new Material[keep.Count];
      for (var i = 0; i < keep.Count; i++)
      {
        mesh.SetTriangles(data.submeshes[keep[i]].indices, i);
        materials[i] = model.Materials[keep[i]];
      }

      if (hasNormals)
      {
        mesh.normals = normals;
      }
      else
      {
        mesh.RecalculateNormals();
      }

      mesh.RecalculateBounds();
      return mesh;
    }

    /// <summary>
    /// Drzewo reagujące na porę roku: pień, liście (osobny obiekt), a w razie potrzeby gałęzie,
    /// kwiaty i owoce — patrz <see cref="SeasonalTree"/>.
    /// </summary>
    public static GameObject SpawnTree(string name, Transform parent, Vector3 localPosition, Vector3 localScale, float yaw, float bareChance)
    {
      // Drzewa są budowane proceduralnie (TreeFactory): pień, gałęzie i korona w jednym stylu i zawsze połączone.
      if (localScale.x > 0f)
      {
        return TreeFactory.Create(name, parent, localPosition, localScale, yaw, UnityEngine.Random.value < bareChance);
      }

      var model = Load(name);
      if (model == null || model.TrunkMesh == null || model.LeafMesh == null)
      {
        return Spawn(name, parent, localPosition, localScale, yaw);
      }

      var root = new GameObject(name);
      root.transform.SetParent(parent, false);
      root.transform.localPosition = localPosition;
      root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
      root.transform.localScale = localScale;
      root.AddComponent<MeshFilter>().sharedMesh = model.TrunkMesh;
      root.AddComponent<MeshRenderer>().sharedMaterials = model.TrunkMaterials;

      var leaves = new GameObject("Leaves");
      leaves.transform.SetParent(root.transform, false);
      leaves.AddComponent<MeshFilter>().sharedMesh = model.LeafMesh;
      leaves.AddComponent<MeshRenderer>().sharedMaterials = model.LeafMaterials;

      SeasonalTree.Attach(root, leaves, model.TrunkMaterials[0], model.CrownCenter, model.CrownExtents, model.TrunkTop, UnityEngine.Random.value < bareChance);
      return root;
    }
  }
}
