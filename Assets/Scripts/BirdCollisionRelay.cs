using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Przekazuje kontakty ptaka do GameManager:
  /// znajdźki (trigger), rury (trigger, −1 HP), podłoże i sufit (kolizja, −1 HP + odbicie).
  /// Wersje "Stay" sprawiają, że po końcu nietykalności dalsze przebywanie w przeszkodzie znów boli.
  /// </summary>
  [RequireComponent(typeof(Collider2D))]
  public sealed class BirdCollisionRelay : MonoBehaviour
  {
    private void OnTriggerEnter2D(Collider2D other) => HandleTrigger(other);

    private void OnTriggerStay2D(Collider2D other) => HandleTrigger(other);

    private void OnCollisionEnter2D(Collision2D collision) => HandleHazard(collision.collider);

    private void OnCollisionStay2D(Collision2D collision) => HandleHazard(collision.collider);

    private static void HandleTrigger(Collider2D other)
    {
      var manager = GameManager.Instance;
      if (manager == null)
      {
        return;
      }

      var pickup = other.GetComponent<Pickup>();
      if (pickup != null)
      {
        manager.CollectPickup(pickup);
        return;
      }

      HandleHazard(other);
    }

    private static void HandleHazard(Collider2D other)
    {
      var manager = GameManager.Instance;
      var hazard = other != null ? other.GetComponentInParent<Hazard>() : null;
      if (manager != null && hazard != null)
      {
        manager.NotifyHazard(hazard.Kind);
      }
    }
  }
}
