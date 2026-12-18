using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Kamera perspektywiczna: lekkie "pływanie" za ptakiem w pionie i potrząsanie po kolizji.
  /// Pozycja logiczna gry się nie zmienia — przesunięcie jest tylko wizualne.
  /// </summary>
  public sealed class CameraRig : MonoBehaviour
  {
    [SerializeField] private float followStrength = 0.12f;

    private Vector3 _basePosition;
    private Transform _target;
    private float _shakeTime;
    private float _shakeDuration;
    private float _shakeAmplitude;
    private float _followY;

    public void Configure(Vector3 basePosition, Transform target)
    {
      _basePosition = basePosition;
      _target = target;
      transform.position = basePosition;
    }

    public void Shake(float amplitude, float duration)
    {
      _shakeAmplitude = amplitude;
      _shakeDuration = duration;
      _shakeTime = duration;
    }

    private void LateUpdate()
    {
      var dt = Time.deltaTime;
      if (_target != null)
      {
        var desired = _target.position.y * followStrength;
        _followY = Mathf.Lerp(_followY, desired, 1f - Mathf.Exp(-3f * dt));
      }

      var offset = new Vector3(0f, _followY, 0f);
      if (_shakeTime > 0f)
      {
        _shakeTime -= dt;
        var strength = _shakeAmplitude * Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
        offset += new Vector3(
          (Mathf.PerlinNoise(Time.time * 40f, 0f) - 0.5f) * 2f * strength,
          (Mathf.PerlinNoise(0f, Time.time * 40f) - 0.5f) * 2f * strength,
          0f);
      }

      transform.position = _basePosition + offset;
    }
  }
}
