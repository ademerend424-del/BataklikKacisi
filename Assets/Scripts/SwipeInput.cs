using UnityEngine;
using UnityEngine.InputSystem;

public enum SwipeDirection { None, Left, Right, Up, Down }

/// <summary>
/// Kaydırma (telefon), fare sürükleme (editör) ve klavye (ok tuşları / WASD / Space)
/// girişlerini tek bir yöne çevirir. PlayerController her karede ReadInput() çağırır.
/// </summary>
public class SwipeInput : MonoBehaviour
{
    [Tooltip("Kaydırma sayılması için parmağın gitmesi gereken mesafe (ekranın kısa kenarına oranla).")]
    public float minSwipeFraction = 0.06f;

    Vector2 startPos;
    bool tracking;
    bool swipeFired;

    public SwipeDirection ReadInput()
    {
        SwipeDirection result = SwipeDirection.None;

        // --- Klavye ---
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) result = SwipeDirection.Left;
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) result = SwipeDirection.Right;
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) result = SwipeDirection.Up;
            else if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) result = SwipeDirection.Down;
        }

        // --- Dokunma, yoksa fare ---
        bool isPressed = false;
        Vector2 pos = Vector2.zero;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.isPressed)
        {
            isPressed = true;
            pos = ts.primaryTouch.position.ReadValue();
        }
        else if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            isPressed = true;
            pos = Mouse.current.position.ReadValue();
        }

        if (isPressed && !tracking)
        {
            tracking = true;
            swipeFired = false;
            startPos = pos;
        }
        else if (isPressed && tracking && !swipeFired)
        {
            Vector2 delta = pos - startPos;
            float minDist = Mathf.Min(Screen.width, Screen.height) * minSwipeFraction;
            if (delta.magnitude >= minDist)
            {
                swipeFired = true; // parmak kalkmadan ikinci kez tetiklenmesin
                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    result = delta.x > 0 ? SwipeDirection.Right : SwipeDirection.Left;
                else
                    result = delta.y > 0 ? SwipeDirection.Up : SwipeDirection.Down;
            }
        }
        else if (!isPressed)
        {
            tracking = false;
        }

        return result;
    }
}
