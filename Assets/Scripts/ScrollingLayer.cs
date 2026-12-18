using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Przewija w lewo wszystkie dzieci obiektu i "zawija" je na prawą stronę.
  /// Wszystkie warstwy 3D poruszają się w świecie z tą samą prędkością co rury,
  /// a paralaksa wynika naturalnie z perspektywy kamery.
  /// </summary>
  public sealed class ScrollingLayer : MonoBehaviour
  {
    [SerializeField] private float speedMultiplier = 1f;
    [SerializeField] private float minX = -16f;
    [SerializeField] private float span = 32f;

    public void Configure(float speedFactor, float leftLimit, float wrapSpan)
    {
      speedMultiplier = speedFactor;
      minX = leftLimit;
      span = wrapSpan;
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      if (manager == null || !manager.IsWorldMoving)
      {
        return;
      }

      var dx = GameWorld.ScrollSpeed * speedMultiplier * Time.deltaTime;
      for (var i = 0; i < transform.childCount; i++)
      {
        var child = transform.GetChild(i);
        var p = child.localPosition;
        p.x -= dx;
        if (p.x < minX)
        {
          p.x += span;
        }

        child.localPosition = p;
      }
    }
  }
}
