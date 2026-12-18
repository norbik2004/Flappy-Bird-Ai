using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Wektor obserwacji i stałe nagród dla agenta RL (sekcja "Formalizacja problemu RL/MDP").
  /// Wszystkie wartości są znormalizowane, aby ułatwić uczenie sieci neuronowej po stronie Pythona.
  /// </summary>
  public static class AgentObservation
  {
    public const int Size = 18;

    // Funkcja nagrody (do uzgodnienia z raportem — gra ma teraz 3 HP i znajdźki).
    public const float RewardPipePassed = 10f;
    public const float RewardHit = -30f;        // utrata 1 HP
    public const float RewardCollision = -100f; // utrata ostatniego HP (koniec epizodu)
    public const float RewardStep = -0.01f;

    /// <summary>
    /// [0]  pozycja ptaka Y (0 = podłoże, 1 = sufit)
    /// [1]  prędkość pionowa ptaka (−1..1)
    /// [2]  odległość pozioma do najbliższej rury (0..1)
    /// [3]  środek szczeliny (0..1)
    /// [4]  szerokość szczeliny (względem wysokości obszaru gry)
    /// [5]  prędkość pionowa szczeliny (ruchome rury, −1..1)
    /// [6]  mnożnik prędkości gry − 1
    /// [7]  HP / MaxHealth
    /// [8]  odległość pozioma do najbliższej znajdźki (0..1, 1 = brak)
    /// [9]  różnica wysokości znajdźka − ptak (−1..1)
    /// [10] rodzaj znajdźki (0..1, kind / 11; −1 = brak)
    /// [11..15] pozostały czas efektów: szeroka szczelina, ruchome rury, przyspieszenie, spowolnienie, losowe przeszkody
    /// [16] typ najbliższego słupa (0..1, type / 5, 6 typów słupów)
    /// [17] seria słupów bez trafienia (0..1, streak / 16)
    /// </summary>
    public static float[] Collect(GameManager manager)
    {
      var obs = new float[Size];
      if (manager == null || manager.Bird == null)
      {
        return obs;
      }

      var height = GameWorld.CeilingBottomY - GameWorld.GroundTopY;
      var bird = manager.Bird.transform.position;
      var maxDistance = Mathf.Max(1f, GameWorld.PipeSpawnX - GameWorld.BirdX);
      obs[0] = Mathf.Clamp01((bird.y - GameWorld.GroundTopY) / height);
      obs[1] = Mathf.Clamp(manager.Bird.VerticalVelocity / 10f, -1f, 1f);

      var spawner = manager.Spawner;
      var pipe = spawner != null ? spawner.GetNearestPipeAhead(bird.x) : null;
      if (pipe != null)
      {
        obs[2] = Mathf.Clamp01((pipe.transform.position.x - bird.x) / maxDistance);
        obs[3] = Mathf.Clamp01((pipe.GapCenterY - GameWorld.GroundTopY) / height);
        obs[4] = pipe.GapHeight / height;
        obs[5] = Mathf.Clamp(pipe.GapVelocityY / 3f, -1f, 1f);
        obs[16] = (int)pipe.Type / (float)(PipeInfo.TypeCount - 1);
      }
      else
      {
        obs[2] = 1f;
        obs[3] = 0.5f;
        obs[4] = 1f;
      }

      obs[6] = GameWorld.SpeedMultiplier - 1f;
      obs[7] = manager.Health / (float)GameManager.MaxHealth;

      var pickup = spawner != null ? spawner.GetNearestPickupAhead(bird.x) : null;
      if (pickup != null)
      {
        obs[8] = Mathf.Clamp01((pickup.transform.position.x - bird.x) / maxDistance);
        obs[9] = Mathf.Clamp((pickup.transform.position.y - bird.y) / height, -1f, 1f);
        obs[10] = (int)pickup.Kind / (float)(PickupInfo.KindCount - 1);
      }
      else
      {
        obs[8] = 1f;
        obs[10] = -1f;
      }

      if (spawner != null)
      {
        var effects = spawner.Effects;
        obs[11] = effects.Normalized(PickupKind.WideGap);
        obs[12] = effects.Normalized(PickupKind.MovingPipes);
        obs[13] = effects.Normalized(PickupKind.SpeedUp);
        obs[14] = effects.Normalized(PickupKind.SlowDown);
        obs[15] = effects.Normalized(PickupKind.RandomLayout);
      }

      obs[17] = Mathf.Clamp01(manager.Streak / 16f);
      return obs;
    }
  }
}
