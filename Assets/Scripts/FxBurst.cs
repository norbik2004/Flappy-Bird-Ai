using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Prosty efekt cząsteczkowy z małych brył 3D (puch przy skoku, pióra przy zderzeniu).
  /// Nie wymaga materiałów cząsteczek — używa tego samego shadera co reszta świata.
  /// </summary>
  public sealed class FxBurst : MonoBehaviour
  {
    private struct Piece
    {
      public Transform Transform;
      public Vector3 Velocity;
      public Vector3 Spin;
      public float StartScale;
    }

    private Piece[] _pieces;
    private float _life;
    private float _age;
    private float _gravity;

    public static void Spawn(
      Vector3 position,
      int count,
      Color color,
      PrimitiveType shape,
      float size,
      float speed,
      float life,
      float gravity,
      Vector3 bias)
    {
      var root = new GameObject("FxBurst");
      root.transform.position = position;
      var fx = root.AddComponent<FxBurst>();
      fx._life = life;
      fx._gravity = gravity;
      fx._pieces = new Piece[count];
      var material = ArtLibrary.StylizedFixed(color, null, 0.4f);

      for (var i = 0; i < count; i++)
      {
        var piece = ArtLibrary.CreatePrimitive(shape, "Piece", root.transform, material);
        var scale = size * Random.Range(0.6f, 1.2f);
        piece.transform.localScale = Vector3.one * scale;
        piece.transform.localRotation = Random.rotation;
        fx._pieces[i] = new Piece
        {
          Transform = piece.transform,
          Velocity = (Random.insideUnitSphere * speed) + bias,
          Spin = Random.insideUnitSphere * 540f,
          StartScale = scale,
        };
      }
    }

    private void Update()
    {
      var dt = Time.deltaTime;
      _age += dt;
      var t = Mathf.Clamp01(_age / _life);

      for (var i = 0; i < _pieces.Length; i++)
      {
        ref var p = ref _pieces[i];
        p.Velocity += Vector3.down * (_gravity * dt);
        p.Velocity *= 1f - Mathf.Clamp01(dt * 1.5f);
        p.Transform.localPosition += p.Velocity * dt;
        p.Transform.localRotation *= Quaternion.Euler(p.Spin * dt);
        p.Transform.localScale = Vector3.one * (p.StartScale * (1f - (t * t)));
      }

      if (_age >= _life)
      {
        Destroy(gameObject);
      }
    }
  }
}
