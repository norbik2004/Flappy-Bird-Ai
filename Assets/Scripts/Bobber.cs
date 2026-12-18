using UnityEngine;

namespace FlappyBird
{
  /// <summary>Łagodne unoszenie się w pionie (balony).</summary>
  public sealed class Bobber : MonoBehaviour
  {
    [SerializeField] private float amplitude = 0.5f;
    [SerializeField] private float frequency = 0.4f;
    private float _phase;
    private float _lastOffset;

    public void Configure(float amp, float freq)
    {
      amplitude = amp;
      frequency = freq;
      _phase = Random.Range(0f, 10f);
    }

    private void Update()
    {
      var offset = Mathf.Sin((Time.time * frequency * Mathf.PI * 2f) + _phase) * amplitude;
      var p = transform.localPosition;
      p.y += offset - _lastOffset;
      transform.localPosition = p;
      _lastOffset = offset;
    }
  }
}
