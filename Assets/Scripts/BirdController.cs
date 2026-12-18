using UnityEngine;

namespace FlappyBird
{
  /// <summary>
  /// Sterowanie ptakiem: grawitacja + impuls skoku (fizyka 2D w płaszczyźnie XY).
  /// Zgodnie z raportem: akcje {0 = brak skoku, 1 = skok}.
  /// </summary>
  [RequireComponent(typeof(Rigidbody2D))]
  public sealed class BirdController : MonoBehaviour
  {
    [SerializeField] private float jumpForce = 5.5f;
    [SerializeField] private float maxFallSpeed = -8f;
    [SerializeField] private float gravityScale = 2.2f;

    /// <summary>Gdy true, skok czyta klawiaturę/mysz. Agent RL może to wyłączyć i wołać Flap().</summary>
    [SerializeField] private bool readPlayerInput = true;

    private Rigidbody2D _body;
    private bool _alive = true;
    private bool _controllable;
    private int _lastFlapFrame = -1;
    private float _manualVy;
    private CircleCollider2D _collider;
    private float _baseRadius = 0.32f;
    private PhysicsMaterial2D _ragdollMaterial;

    public event System.Action Flapped;
    public event System.Action Died;
    public event System.Action Hit;

    /// <summary>Prędkość pionowa (gdy fizyka wyłączona — wartość ustawiona ręcznie, np. podczas powrotu do gniazda).</summary>
    public float VerticalVelocity => _body != null && _body.simulated ? _body.linearVelocity.y : _manualVy;
    public bool IsAlive => _alive;
    public bool IsControllable => _controllable;

    public bool ReadPlayerInput
    {
      get => readPlayerInput;
      set => readPlayerInput = value;
    }

    private void Awake()
    {
      _body = GetComponent<Rigidbody2D>();
      _collider = GetComponent<CircleCollider2D>();
      if (_collider != null)
      {
        _baseRadius = _collider.radius;
      }

      _body.gravityScale = gravityScale;
      _body.freezeRotation = true;
      _body.interpolation = RigidbodyInterpolation2D.Interpolate;
      _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    private void Update()
    {
      if (_controllable && readPlayerInput && FlapInput.WasPressedThisFrame())
      {
        Flap();
      }
    }

    /// <summary>Pionowe przyspieszenie od wiatru (zima), m/s²; dodatnie = w górę.</summary>
    public float WindAcceleration { get; set; }

    private void FixedUpdate()
    {
      if (_body == null || !_body.simulated)
      {
        return;
      }

      var velocity = _body.linearVelocity;
      if (_alive && _controllable && WindAcceleration != 0f)
      {
        velocity.y += WindAcceleration * Time.fixedDeltaTime;
        _body.linearVelocity = velocity;
      }

      if (velocity.y < maxFallSpeed)
      {
        _body.linearVelocity = new Vector2(velocity.x, maxFallSpeed);
      }
    }

    /// <summary>Akcja 1 — skok.</summary>
    public void Flap()
    {
      // Jeden skok na klatkę (start epizodu i odczyt wejścia mogą trafić w tę samą klatkę).
      if (!_alive || !_controllable || _body == null || _lastFlapFrame == Time.frameCount)
      {
        return;
      }

      _lastFlapFrame = Time.frameCount;
      _body.linearVelocity = new Vector2(0f, jumpForce);
      Flapped?.Invoke();
    }

    /// <summary>
    /// Włącza/wyłącza sterowanie i fizykę. Na ekranie startowym ptak "wisi" w miejscu.
    /// </summary>
    public void SetControllable(bool controllable)
    {
      _controllable = controllable;
      _body.simulated = controllable;
      if (!controllable)
      {
        _body.linearVelocity = Vector2.zero;
        _manualVy = 0f;
      }
    }

    /// <summary>
    /// Utrata 1 HP (bez śmierci): odbicie od podłoża/sufitu, przelot przez rurę bez zmiany toru.
    /// </summary>
    public void TakeHit(HazardKind kind)
    {
      if (!_alive)
      {
        return;
      }

      Bounce(kind);
      Hit?.Invoke();
    }

    /// <summary>Odbicie od podłoża/sufitu bez utraty HP (np. gdy uderzenie zablokowała tarcza).</summary>
    public void Bounce(HazardKind kind)
    {
      if (!_alive || !_body.simulated)
      {
        return;
      }

      switch (kind)
      {
        case HazardKind.Ground:
          _body.linearVelocity = new Vector2(0f, jumpForce * 1.15f);
          break;
        case HazardKind.Ceiling:
          _body.linearVelocity = new Vector2(0f, -2.5f);
          break;
      }
    }

    /// <summary>Skaluje kolider ptaka (efekt "Mały ptak").</summary>
    public void SetSizeScale(float scale)
    {
      if (_collider != null)
      {
        _collider.radius = _baseRadius * scale;
      }
    }

    /// <summary>Śmierć: koniec sterowania, ptak spada na ziemię.</summary>
    public void Die()
    {
      if (!_alive)
      {
        return;
      }

      _alive = false;
      _controllable = false;
      _body.simulated = true;

      // Ragdoll: ptak przestaje być "zamrożony" w obrocie, koziołkuje, odbija się i toczy
      // po podłożu oraz słupkach (rury stają się lite — patrz PipeSpawner.SetPipesSolid).
      _body.freezeRotation = false;
      _body.angularDamping = 0.6f;
      _body.linearDamping = 0.15f;
      _body.linearVelocity = new Vector2(-1.2f, Mathf.Min(_body.linearVelocity.y, 2f) + 1.5f);
      _body.angularVelocity = Random.Range(220f, 420f) * (Random.value < 0.5f ? -1f : 1f);
      if (_collider != null)
      {
        _ragdollMaterial ??= new PhysicsMaterial2D("BirdRagdoll") { bounciness = 0.38f, friction = 0.7f };
        _collider.sharedMaterial = _ragdollMaterial;
        _collider.radius = _baseRadius * 0.9f;
      }

      Died?.Invoke();
    }

    /// <summary>Ręczne przesunięcie ptaka (fizyka wyłączona) — powrót do gniazda.</summary>
    public void MoveManually(Vector3 position, float verticalVelocity)
    {
      _manualVy = verticalVelocity;
      transform.position = position;
      _body.position = position;
    }

    public void ResetBird(Vector3 position)
    {
      _alive = true;
      _body.freezeRotation = true;
      _body.angularVelocity = 0f;
      _body.angularDamping = 0.05f;
      _body.linearDamping = 0f;
      _body.linearVelocity = Vector2.zero;
      _body.rotation = 0f;
      _body.position = position;
      transform.position = position;
      transform.rotation = Quaternion.identity;
      if (_collider != null)
      {
        _collider.sharedMaterial = null;
        _collider.radius = _baseRadius;
      }
    }
  }
}
