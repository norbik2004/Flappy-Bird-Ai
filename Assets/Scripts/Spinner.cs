using UnityEngine;

namespace FlappyBird
{
  /// <summary>Stały obrót (np. śmigła wiatraka).</summary>
  public sealed class Spinner : MonoBehaviour
  {
    [SerializeField] private Vector3 degreesPerSecond;

    [SerializeField] private bool onlyWhilePlaying;

    /// <summary>Prędkość kątowa wokół osi Z (stopnie/s) — dla bota przewidującego położenie belki.</summary>
    public float ZSpeed => degreesPerSecond.z;

    public void Configure(Vector3 speed, bool whilePlaying = false)
    {
      degreesPerSecond = speed;
      onlyWhilePlaying = whilePlaying;
    }

    private void Update()
    {
      if (onlyWhilePlaying)
      {
        var manager = GameManager.Instance;
        if (manager == null || !manager.IsPlaying)
        {
          return;
        }
      }

      transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
    }
  }
}
