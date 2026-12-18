using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Miękki cień pod ptakiem na podłożu — mocno wzmacnia wrażenie głębi 3D.
  /// </summary>
  public sealed class BirdShadow : MonoBehaviour
  {
    private Transform _bird;
    private Material _material;
    private float _baseAlpha;

    public void Configure(Transform bird, Material material, float baseAlpha)
    {
      _bird = bird;
      _material = material;
      _baseAlpha = baseAlpha;
    }

    private void LateUpdate()
    {
      if (_bird == null)
      {
        return;
      }

      var height = Mathf.Max(0f, _bird.position.y - GameWorld.GroundTopY);
      var t = Mathf.Clamp01(height / 8f);
      transform.position = new Vector3(_bird.position.x, GameWorld.GroundTopY + 0.03f, 0f);
      var size = Mathf.Lerp(1.1f, 0.45f, t);
      transform.localScale = new Vector3(size, size * 0.8f, 1f);

      if (_material != null)
      {
        _material.SetColor("_BaseColor", new Color(0.05f, 0.12f, 0.08f, Mathf.Lerp(_baseAlpha, _baseAlpha * 0.35f, t)));
      }
    }
  }
}
