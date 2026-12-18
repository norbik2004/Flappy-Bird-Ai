using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Materiały, proceduralne tekstury i globalne oświetlenie stylizowanego 3D.
  /// Projekt używa Renderer2D (URP), więc światło 3D jest symulowane shaderem
  /// FlappyBird/Stylized3D na podstawie zmiennych globalnych.
  /// </summary>
  public static class ArtLibrary
  {
    private const string StylizedShaderName = "FlappyBird/Stylized3D";
    private const string UnlitShaderName = "FlappyBird/UnlitTransparent";

    public static readonly Color SkyTop = new(0.32f, 0.58f, 0.92f);
    public static readonly Color SkyHorizon = new(0.78f, 0.9f, 0.98f);

    private static readonly Dictionary<string, Material> StylizedCache = new();
    private static Shader _stylized;
    private static Shader _unlit;

    /// <summary>Ustawia globalne parametry światła używane przez shader Stylized3D.</summary>
    public static void ApplyLighting()
    {
      var sunDirection = Quaternion.Euler(48f, -35f, 0f) * Vector3.back;
      Shader.SetGlobalVector("_FB_LightDir", sunDirection.normalized);
      Shader.SetGlobalColor("_FB_LightColor", new Color(0.78f, 0.74f, 0.66f));
      Shader.SetGlobalColor("_FB_SkyColor", new Color(0.55f, 0.62f, 0.72f));
      Shader.SetGlobalColor("_FB_GroundColor", new Color(0.3f, 0.3f, 0.32f));
      Shader.SetGlobalColor("_FB_FogColor", SkyHorizon);
      Shader.SetGlobalVector("_FB_FogParams", new Vector4(26f, 120f, 0f, 0f));
      Shader.SetGlobalVector("_FB_FoliageTint", Vector4.one);
      Shader.SetGlobalVector("_FB_Season", Vector4.zero);
    }

    /// <summary>Materiał z cieniowaniem 3D (cache wg koloru i tekstury).</summary>
    /// <summary>Materiał, który NIE zmienia się wraz z porą roku (ptak, rury, znajdźki — mają być czytelne).</summary>
    public static Material StylizedFixed(Color color, Texture2D texture = null, float rim = 0.3f, float fog = 1f)
    {
      return Stylized(color, texture, rim, fog, 0f);
    }

    /// <param name="season">0 = bez wpływu pory roku, 1 = pełny wpływ (liście, śnieg).</param>
    public static Material Stylized(Color color, Texture2D texture = null, float rim = 0.3f, float fog = 1f, float season = 1f)
    {
      var key = $"{ColorUtility.ToHtmlStringRGBA(color)}|{(texture != null ? texture.GetInstanceID() : 0)}|{rim:F2}|{fog:F2}|{season:F1}";
      if (StylizedCache.TryGetValue(key, out var cached) && cached != null)
      {
        return cached;
      }

      _stylized ??= Shader.Find(StylizedShaderName);
      Material material;
      if (_stylized != null)
      {
        material = new Material(_stylized);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_RimStrength", rim);
        material.SetFloat("_FogAmount", fog);
        material.SetFloat("_SeasonAmount", season);
        if (texture != null)
        {
          material.SetTexture("_BaseMap", texture);
        }
      }
      else
      {
        Debug.LogWarning($"[FlappyBird] Brak shadera {StylizedShaderName} — używam zastępczego.");
        material = CreateFallbackMaterial(color, texture);
      }

      material.name = $"Stylized_{key}";
      StylizedCache[key] = material;
      return material;
    }

    /// <summary>Nieoświetlony, półprzezroczysty materiał (niebo, cień, efekty).</summary>
    public static Material Unlit(Color color, Texture2D texture = null)
    {
      _unlit ??= Shader.Find(UnlitShaderName);
      var material = _unlit != null ? new Material(_unlit) : CreateFallbackMaterial(color, texture);
      if (material.HasProperty("_BaseColor"))
      {
        material.SetColor("_BaseColor", color);
      }

      if (texture != null && material.HasProperty("_BaseMap"))
      {
        material.SetTexture("_BaseMap", texture);
      }

      return material;
    }

    /// <summary>Tworzy prymityw Unity bez kolidera 3D (kolizje są w fizyce 2D).</summary>
    public static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Material material)
    {
      var go = GameObject.CreatePrimitive(type);
      go.name = name;
      Object.Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(parent, false);
      var renderer = go.GetComponent<MeshRenderer>();
      renderer.sharedMaterial = material;
      renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
      return go;
    }

    /// <summary>Pionowy gradient (dół = horyzont, góra = zenit).</summary>
    public static Texture2D VerticalGradient(Color bottom, Color top, float horizon)
    {
      const int height = 128;
      var texture = new Texture2D(2, height, TextureFormat.RGBA32, false)
      {
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
        name = "SkyGradient",
      };

      for (var y = 0; y < height; y++)
      {
        var v = y / (height - 1f);
        var t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(horizon, 1f, v));
        var color = Color.Lerp(bottom, top, t);
        texture.SetPixel(0, y, color);
        texture.SetPixel(1, y, color);
      }

      texture.Apply();
      return texture;
    }

    /// <summary>Miękka okrągła plama (cień pod ptakiem).</summary>
    private static Texture2D _radialBlob;

    public static Texture2D RadialBlob()
    {
      if (_radialBlob != null)
      {
        return _radialBlob;
      }

      const int size = 64;
      var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
      {
        wrapMode = TextureWrapMode.Clamp,
        filterMode = FilterMode.Bilinear,
        name = "BlobShadow",
      };

      var center = (size - 1) * 0.5f;
      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var d = new Vector2(x - center, y - center).magnitude / center;
          var a = Mathf.Clamp01(1f - d);
          texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
        }
      }

      texture.Apply();
      _radialBlob = texture;
      return texture;
    }

    private static Material CreateFallbackMaterial(Color color, Texture2D texture)
    {
      var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
      var material = new Material(shader);
      if (material.HasProperty("_BaseColor"))
      {
        material.SetColor("_BaseColor", color);
      }

      material.color = color;
      if (texture != null)
      {
        material.mainTexture = texture;
      }

      return material;
    }
  }
}
