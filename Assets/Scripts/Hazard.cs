using UnityEngine;

namespace FlappyBird
{
  public enum HazardKind
  {
    Pipe,
    Ground,
    Ceiling,
  }

  /// <summary>Oznacza kolider, którego dotknięcie odbiera ptakowi 1 HP.</summary>
  public sealed class Hazard : MonoBehaviour
  {
    [SerializeField] private HazardKind kind;

    public HazardKind Kind
    {
      get => kind;
      set => kind = value;
    }
  }
}
