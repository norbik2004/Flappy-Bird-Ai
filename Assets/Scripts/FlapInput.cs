using UnityEngine.InputSystem;

namespace FlappyBird
{
  /// <summary>
  /// Wejście gracza: Spacja / lewy przycisk myszy / dotyk = akcja "skok" (1).
  /// </summary>
  public static class FlapInput
  {
    public static bool WasPressedThisFrame()
    {
      var keyboard = Keyboard.current;
      if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
      {
        return true;
      }

      var mouse = Mouse.current;
      if (mouse != null && mouse.leftButton.wasPressedThisFrame)
      {
        return true;
      }

      var touch = Touchscreen.current;
      return touch != null && touch.primaryTouch.press.wasPressedThisFrame;
    }
  }
}
