using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Cząsteczki pory roku w tle: lato — unoszący się pyłek, jesień — spadające liście,
  /// zima — śnieg, wiosna — płatki kwiatów. Pula obiektów z ruchem zgodnym ze światem
  /// (przewijają się razem z tłem, więc paralaksa wygląda naturalnie).
  /// </summary>
  public sealed class SeasonParticles : MonoBehaviour
  {
    private const int PoolSize = 100;
    private const float MinX = -16f;
    private const float MaxX = 18f;
    private const float Top = 10.5f;

    private struct Particle
    {
      public Transform Transform;
      public MeshFilter Filter;
      public MeshRenderer Renderer;
      public float Fall;
      public float Sway;
      public float Phase;
      public float Spin;
      public float Size;
    }

    private Particle[] _pool;
    private int _active;
    private Season _season = Season.Summer;
    private Mesh _sphere;
    private Mesh _cube;
    private Material _pollen;
    private Material _snow;
    private Material[] _leaves;
    private Material[] _petals;

    public static SeasonParticles Create(Transform parent)
    {
      var go = new GameObject("SeasonParticles");
      go.transform.SetParent(parent, false);
      var particles = go.AddComponent<SeasonParticles>();
      particles.Build();
      return particles;
    }

    private void Build()
    {
      _sphere = PrimitiveMesh(PrimitiveType.Sphere);
      _cube = PrimitiveMesh(PrimitiveType.Cube);

      _pollen = ArtLibrary.Unlit(new Color(1f, 0.95f, 0.6f, 0.8f));
      _snow = ArtLibrary.Unlit(new Color(1f, 1f, 1f, 0.95f));
      _leaves = new[]
      {
        ArtLibrary.Unlit(new Color(0.95f, 0.5f, 0.12f)),
        ArtLibrary.Unlit(new Color(0.85f, 0.25f, 0.12f)),
        ArtLibrary.Unlit(new Color(0.95f, 0.78f, 0.2f)),
      };
      _petals = new[]
      {
        ArtLibrary.Unlit(new Color(1f, 0.72f, 0.82f)),
        ArtLibrary.Unlit(new Color(1f, 0.92f, 0.95f)),
      };

      _pool = new Particle[PoolSize];
      for (var i = 0; i < PoolSize; i++)
      {
        var go = new GameObject($"P_{i}");
        go.transform.SetParent(transform, false);
        var filter = go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _pool[i] = new Particle { Transform = go.transform, Filter = filter, Renderer = renderer };
        go.SetActive(false);
      }
    }

    private static Mesh PrimitiveMesh(PrimitiveType type)
    {
      var temp = GameObject.CreatePrimitive(type);
      var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
      Destroy(temp);
      return mesh;
    }

    public void SetSeason(Season season)
    {
      _season = season;
      _active = season switch
      {
        Season.Winter => 100,
        Season.Autumn => 55,
        Season.Spring => 45,
        _ => 18,
      };

      for (var i = 0; i < _pool.Length; i++)
      {
        var on = i < _active;
        _pool[i].Transform.gameObject.SetActive(on);
        if (on)
        {
          Setup(i, true);
        }
      }
    }

    private void Setup(int index, bool scatter)
    {
      var p = _pool[index];
      var near = Random.value < 0.14f;
      p.Transform.localPosition = new Vector3(
        Random.Range(MinX, MaxX),
        scatter ? Random.Range(GameWorld.GroundTopY, Top) : Top + Random.Range(0f, 2f),
        near ? Random.Range(-7f, -2.5f) : Random.Range(1.5f, 9f));
      p.Phase = Random.Range(0f, 10f);
      p.Spin = Random.Range(-160f, 160f);

      switch (_season)
      {
        case Season.Winter:
          p.Filter.sharedMesh = _sphere;
          p.Renderer.sharedMaterial = _snow;
          p.Size = Random.Range(0.07f, 0.13f) * (near ? 1.7f : 1f);
          p.Fall = Random.Range(0.8f, 1.5f);
          p.Sway = 0.25f;
          p.Transform.localScale = Vector3.one * p.Size;
          break;
        case Season.Autumn:
          p.Filter.sharedMesh = _cube;
          p.Renderer.sharedMaterial = _leaves[Random.Range(0, _leaves.Length)];
          p.Size = Random.Range(0.16f, 0.26f) * (near ? 1.5f : 1f);
          p.Fall = Random.Range(0.9f, 1.8f);
          p.Sway = 0.8f;
          p.Transform.localScale = new Vector3(p.Size, p.Size * 0.06f, p.Size * 0.7f);
          break;
        case Season.Spring:
          p.Filter.sharedMesh = _sphere;
          p.Renderer.sharedMaterial = _petals[Random.Range(0, _petals.Length)];
          p.Size = Random.Range(0.1f, 0.17f) * (near ? 1.5f : 1f);
          p.Fall = Random.Range(0.6f, 1.2f);
          p.Sway = 0.6f;
          p.Transform.localScale = new Vector3(p.Size, p.Size * 0.3f, p.Size * 0.7f);
          break;
        default:
          p.Filter.sharedMesh = _sphere;
          p.Renderer.sharedMaterial = _pollen;
          p.Size = Random.Range(0.05f, 0.09f);
          p.Fall = Random.Range(-0.15f, 0.25f); // lekko unosi się i opada
          p.Sway = 0.5f;
          p.Transform.localScale = Vector3.one * p.Size;
          break;
      }

      _pool[index] = p;
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      var world = manager != null && manager.IsWorldMoving ? GameWorld.ScrollSpeed : 0f;
      var dt = Time.deltaTime;

      for (var i = 0; i < _active; i++)
      {
        var p = _pool[i];
        var position = p.Transform.localPosition;
        position.x += (-world - (_season == Season.Summer ? 0f : 0.35f) + (Mathf.Sin((Time.time * 0.7f) + p.Phase) * p.Sway)) * dt;
        position.y -= p.Fall * dt;
        if (_season == Season.Summer)
        {
          position.y += Mathf.Sin((Time.time * 1.3f) + p.Phase) * 0.25f * dt;
        }

        if (position.x < MinX)
        {
          position.x += MaxX - MinX;
        }

        if (position.y < GameWorld.GroundTopY - 0.1f || position.y > Top + 3f)
        {
          Setup(i, false);
          continue;
        }

        p.Transform.localPosition = position;
        if (_season == Season.Autumn || _season == Season.Spring)
        {
          p.Transform.Rotate(new Vector3(p.Spin * 0.6f, p.Spin, p.Spin * 0.3f) * dt, Space.Self);
        }
      }
    }
  }
}
