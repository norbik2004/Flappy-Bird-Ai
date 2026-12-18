using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  public enum Season
  {
    Summer = 0,
    Autumn = 1,
    Winter = 2,
    Spring = 3,
  }

  /// <summary>Wygląd świata w danej porze roku (wszystko przekazywane do shaderów jako zmienne globalne).</summary>
  public struct SeasonPalette
  {
    public Color Foliage;       // mnożnik koloru zieleni
    public float Snow;          // pokrywa śnieżna 0..1
    public float Desaturation;  // odbarwienie liści 0..1
    public float Recolor;       // 1 = kolor liści z jasności zieleni (brak zieleni w ogóle)
    public Color Fog;
    public Color SkyTint;       // mnożnik koloru nieba i mgiełki
    public Color Light;
    public Color SkyAmbient;
    public Color GroundAmbient;

    public static SeasonPalette Lerp(SeasonPalette a, SeasonPalette b, float t) => new()
    {
      Foliage = Color.Lerp(a.Foliage, b.Foliage, t),
      Snow = Mathf.Lerp(a.Snow, b.Snow, t),
      Desaturation = Mathf.Lerp(a.Desaturation, b.Desaturation, t),
      Recolor = Mathf.Lerp(a.Recolor, b.Recolor, t),
      Fog = Color.Lerp(a.Fog, b.Fog, t),
      SkyTint = Color.Lerp(a.SkyTint, b.SkyTint, t),
      Light = Color.Lerp(a.Light, b.Light, t),
      SkyAmbient = Color.Lerp(a.SkyAmbient, b.SkyAmbient, t),
      GroundAmbient = Color.Lerp(a.GroundAmbient, b.GroundAmbient, t),
    };
  }

  /// <summary>
  /// Efekty rozgrywki zależne od pory roku (lato = bez zmian):
  ///  • jesień — "żniwa": znajdźki pojawiają się częściej, a monety i diamenty dają ×2 punktów,
  ///  • zima — bazowy mnożnik punktów ×1,2, ale wieją porywy wiatru spychające ptaka w górę lub w dół,
  ///  • wiosna — "roztopy": szczeliny między rurami są o 10% szersze.
  /// </summary>
  public static class SeasonEffects
  {
    public static float ScoreMultiplier(Season s) => s == Season.Winter ? 1.2f : 1f;
    public static float GapScale(Season s) => s == Season.Spring ? 1.1f : 1f;
    public static float PickupIntervalScale(Season s) => s == Season.Autumn ? 0.65f : 1f;
    public static int BonusMultiplier(Season s) => s == Season.Autumn ? 2 : 1;
    public static bool Windy(Season s) => s == Season.Winter;

    public static string Description(Season s) => s switch
    {
      Season.Autumn => "żniwa: więcej znajdziek, monety ×2",
      Season.Winter => "wiatr, punkty ×1,2",
      Season.Spring => "szersze szczeliny",
      _ => "bez zmian",
    };
  }

  public static class SeasonInfo
  {
    public static string Name(Season season) => season switch
    {
      Season.Summer => "Lato",
      Season.Autumn => "Jesień",
      Season.Winter => "Zima",
      Season.Spring => "Wiosna",
      _ => season.ToString(),
    };

    /// <summary>Kolejność: lato → jesień → zima → wiosna → lato...</summary>
    public static Season Next(Season season) => (Season)(((int)season + 1) % 4);

    public static SeasonPalette Palette(Season season) => season switch
    {
      Season.Autumn => new SeasonPalette
      {
        Foliage = new Color(1.55f, 0.82f, 0.22f),
        Snow = 0f,
        Desaturation = 0f,
        Recolor = 1f,
        Fog = new Color(0.94f, 0.83f, 0.7f),
        SkyTint = new Color(1f, 0.89f, 0.8f),
        Light = new Color(0.86f, 0.7f, 0.52f),
        SkyAmbient = new Color(0.62f, 0.58f, 0.6f),
        GroundAmbient = new Color(0.32f, 0.28f, 0.26f),
      },
      Season.Winter => new SeasonPalette
      {
        Foliage = new Color(1.2f, 1.25f, 1.3f),
        Snow = 1f,
        Desaturation = 0.55f,
        Fog = new Color(0.88f, 0.92f, 0.97f),
        SkyTint = new Color(0.88f, 0.93f, 1f),
        Light = new Color(0.7f, 0.74f, 0.82f),
        SkyAmbient = new Color(0.62f, 0.68f, 0.78f),
        GroundAmbient = new Color(0.34f, 0.36f, 0.4f),
      },
      Season.Spring => new SeasonPalette
      {
        Foliage = new Color(1.05f, 1.14f, 0.92f),
        Snow = 0f,
        Desaturation = 0f,
        Fog = new Color(0.86f, 0.94f, 0.96f),
        SkyTint = new Color(0.98f, 1.02f, 1.04f),
        Light = new Color(0.8f, 0.76f, 0.7f),
        SkyAmbient = new Color(0.58f, 0.66f, 0.75f),
        GroundAmbient = new Color(0.3f, 0.32f, 0.34f),
      },
      _ => new SeasonPalette
      {
        Foliage = Color.white,
        Snow = 0f,
        Desaturation = 0f,
        Fog = ArtLibrary.SkyHorizon,
        SkyTint = Color.white,
        Light = new Color(0.78f, 0.74f, 0.66f),
        SkyAmbient = new Color(0.55f, 0.62f, 0.72f),
        GroundAmbient = new Color(0.3f, 0.3f, 0.32f),
      },
    };
  }

  /// <summary>
  /// Zarządza porą roku: płynnie przechodzi między paletami, ustawia globalne parametry
  /// shadera (kolor liści, śnieg, mgła, światło), tonuje niebo i uruchamia cząsteczki sezonowe.
  /// </summary>
  public sealed class SeasonController : MonoBehaviour
  {
    private const float TransitionTime = 3.2f;

    private sealed class Tinted
    {
      public Material Material;
      public Color BaseColor;
    }

    private readonly List<Tinted> _tinted = new();
    private SeasonPalette _from;
    private SeasonPalette _to;
    private float _t = 1f;
    private SeasonParticles _particles;

    public static SeasonController Instance { get; private set; }
    public Season Current { get; private set; } = Season.Summer;

    public event Action<Season> SeasonChanged;

    public static SeasonController Create()
    {
      var go = new GameObject("SeasonController");
      var controller = go.AddComponent<SeasonController>();
      Instance = controller;
      controller._particles = SeasonParticles.Create(go.transform);
      controller.SetSeason(Season.Summer, true);
      return controller;
    }

    private void OnDestroy()
    {
      if (Instance == this)
      {
        Instance = null;
      }
    }

    /// <summary>Materiał nieba/mgiełki, którego kolor ma być mnożony przez ton pory roku.</summary>
    public void RegisterTinted(Material material)
    {
      if (material != null && material.HasProperty("_BaseColor"))
      {
        _tinted.Add(new Tinted { Material = material, BaseColor = material.GetColor("_BaseColor") });
      }
    }

    public void SetSeason(Season season, bool instant = false)
    {
      var palette = SeasonInfo.Palette(season);
      if (instant)
      {
        _from = palette;
        _to = palette;
        _t = 1f;
        Apply(palette);
      }
      else
      {
        _from = Current == season && _t >= 1f ? palette : Shown();
        _to = palette;
        _t = 0f;
      }

      var changed = Current != season;
      Current = season;
      _particles?.SetSeason(season);
      if (changed)
      {
        SeasonChanged?.Invoke(season);
      }
    }

    private SeasonPalette Shown() => SeasonPalette.Lerp(_from, _to, Mathf.SmoothStep(0f, 1f, _t));

    private void Update()
    {
      if (_t >= 1f)
      {
        return;
      }

      _t = Mathf.Min(1f, _t + (Time.deltaTime / TransitionTime));
      Apply(Shown());
    }

    private void Apply(SeasonPalette p)
    {
      Shader.SetGlobalVector("_FB_FoliageTint", new Vector4(p.Foliage.r, p.Foliage.g, p.Foliage.b, 1f));
      Shader.SetGlobalVector("_FB_Season", new Vector4(p.Snow, p.Desaturation, p.Recolor, 0f));
      Shader.SetGlobalColor("_FB_FogColor", p.Fog);
      Shader.SetGlobalColor("_FB_LightColor", p.Light);
      Shader.SetGlobalColor("_FB_SkyColor", p.SkyAmbient);
      Shader.SetGlobalColor("_FB_GroundColor", p.GroundAmbient);

      foreach (var entry in _tinted)
      {
        if (entry.Material == null)
        {
          continue;
        }

        var c = entry.BaseColor;
        entry.Material.SetColor("_BaseColor", new Color(c.r * p.SkyTint.r, c.g * p.SkyTint.g, c.b * p.SkyTint.b, c.a));
      }
    }
  }
}
