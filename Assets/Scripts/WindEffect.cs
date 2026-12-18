using System.Collections.Generic;
using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Wizualizacja zimowego wiatru: białe smugi przelatujące przez ekran w kierunku podmuchu
  /// (ukośnie w górę albo w dół). Gęstość i długość smug rosną z siłą wiatru.
  /// </summary>
  public sealed class WindEffect : MonoBehaviour
  {
    private const int Count = 46;
    private const float Z = -3f;
    private const float MinX = -8f;
    private const float MaxX = 10.5f;
    private const float MinY = -3.2f;
    private const float MaxY = 4.8f;

    private sealed class Streak
    {
      public Transform Transform;
      public Vector2 Position;
      public float Speed;
      public float Length;
      public float Threshold; // smuga pojawia się, gdy intensywność wiatru przekroczy ten próg
    }

    private readonly List<Streak> _streaks = new();

    public static WindEffect Create()
    {
      var go = new GameObject("WindEffect");
      var effect = go.AddComponent<WindEffect>();
      var material = ArtLibrary.Unlit(new Color(1f, 1f, 1f, 0.5f));
      for (var i = 0; i < Count; i++)
      {
        var quad = ArtLibrary.CreatePrimitive(PrimitiveType.Quad, "Streak", go.transform, material);
        quad.SetActive(false);
        effect._streaks.Add(new Streak
        {
          Transform = quad.transform,
          Position = new Vector2(Random.Range(MinX, MaxX), Random.Range(MinY, MaxY)),
          Speed = Random.Range(0.8f, 1.3f),
          Length = Random.Range(0.9f, 2.2f),
          Threshold = i / (float)Count,
        });
      }

      return effect;
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      var direction = manager != null ? manager.WindDirection : 0f;
      var intensity = manager != null ? manager.WindIntensity : 0f;

      foreach (var streak in _streaks)
      {
        var visible = intensity > 0.02f && direction != 0f && streak.Threshold < intensity;
        if (streak.Transform.gameObject.activeSelf != visible)
        {
          streak.Transform.gameObject.SetActive(visible);
        }

        if (!visible)
        {
          continue;
        }

        var velocity = new Vector2(-18f * streak.Speed, direction * 11f * streak.Speed * (0.4f + intensity));
        streak.Position += velocity * Time.deltaTime;
        if (streak.Position.x < MinX || streak.Position.y < MinY - 1f || streak.Position.y > MaxY + 1f)
        {
          // Wraca z prawej strony; pionowo losowo, żeby wiatr wypełniał cały ekran.
          streak.Position = new Vector2(Random.Range(MaxX - 4f, MaxX), Random.Range(MinY, MaxY));
        }

        var angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
        streak.Transform.position = new Vector3(streak.Position.x, streak.Position.y, Z);
        streak.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
        streak.Transform.localScale = new Vector3(streak.Length * (0.5f + intensity), 0.035f, 1f);
      }
    }
  }
}
