using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Klucz małych ptaków w oddali: lecą w prawo szybciej niż przewija się świat
  /// i machają skrzydłami. Czysto dekoracyjne (bez kolizji).
  /// </summary>
  public sealed class Flock : MonoBehaviour
  {
    private Transform[] _leftWings = System.Array.Empty<Transform>();
    private Transform[] _rightWings = System.Array.Empty<Transform>();
    private float[] _phases = System.Array.Empty<float>();
    private float _speed;
    private float _wrapMin;
    private float _wrapMax;

    public static Flock Create(Transform parent, Vector3 position, int count, Color color, float speed)
    {
      var go = new GameObject("Flock");
      go.transform.SetParent(parent, false);
      go.transform.localPosition = position;
      var flock = go.AddComponent<Flock>();
      flock._speed = speed;
      flock._wrapMin = -75f;
      flock._wrapMax = 75f;
      flock.Build(count, color);
      return flock;
    }

    private void Build(int count, Color color)
    {
      var body = ArtLibrary.Stylized(color, null, 0.1f);
      _leftWings = new Transform[count];
      _rightWings = new Transform[count];
      _phases = new float[count];

      for (var i = 0; i < count; i++)
      {
        var bird = new GameObject($"Bird_{i}").transform;
        bird.SetParent(transform, false);
        // Klucz w kształcie litery V: ptaki cofają się za przewodnikiem.
        var row = (i + 1) / 2;
        var side = i % 2 == 0 ? 1f : -1f;
        bird.localPosition = new Vector3(-row * 1.3f, Random.Range(-0.2f, 0.2f), row * side * 1.1f);
        bird.localScale = Vector3.one * Random.Range(0.9f, 1.15f);

        var torso = ArtLibrary.CreatePrimitive(PrimitiveType.Sphere, "Body", bird, body);
        torso.transform.localScale = new Vector3(0.7f, 0.35f, 0.35f);

        _leftWings[i] = CreateWing(bird, -1f, body);
        _rightWings[i] = CreateWing(bird, 1f, body);
        _phases[i] = Random.Range(0f, 6f);
      }
    }

    private static Transform CreateWing(Transform bird, float side, Material material)
    {
      var hinge = new GameObject(side < 0f ? "WingL" : "WingR").transform;
      hinge.SetParent(bird, false);
      hinge.localPosition = new Vector3(0f, 0.05f, side * 0.1f);
      var wing = ArtLibrary.CreatePrimitive(PrimitiveType.Cube, "Wing", hinge, material);
      wing.transform.localPosition = new Vector3(-0.05f, 0f, side * 0.5f);
      wing.transform.localScale = new Vector3(0.38f, 0.03f, 1f);
      return hinge;
    }

    private void Update()
    {
      var manager = GameManager.Instance;
      var world = manager != null && manager.IsWorldMoving ? GameWorld.ScrollSpeed : 0f;
      var p = transform.localPosition;
      p.x += (_speed - world) * Time.deltaTime;
      if (p.x > _wrapMax)
      {
        p.x = _wrapMin;
      }
      else if (p.x < _wrapMin)
      {
        p.x = _wrapMax;
      }

      transform.localPosition = p;

      for (var i = 0; i < _phases.Length; i++)
      {
        var flap = Mathf.Sin((Time.time * 7f) + _phases[i]) * 38f;
        _leftWings[i].localRotation = Quaternion.Euler(flap, 0f, 0f);
        _rightWings[i].localRotation = Quaternion.Euler(-flap, 0f, 0f);
      }
    }
  }
}
