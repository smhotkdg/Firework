using UnityEngine;
using UnityEngine.InputSystem;

namespace Fireworks
{
    /// <summary>
    /// 화면 모드. 기본은 모니터 해상도의 전체화면(테두리 없음).
    /// 창 모드는 모니터에 다 들어오는 16:9 크기로 연다 (제목 표시줄·작업 표시줄에 가려 아래가 잘리지 않게).
    /// F11 또는 Alt+Enter로 전환하고, 선택은 저장한다. Unity가 기억한 마지막 창 크기보다 이 설정이 우선한다.
    /// </summary>
    public sealed class DisplayMode : MonoBehaviour
    {
        public static bool Windowed => GameOptions.Get(Option.Windowed) == 1;
        public static void Toggle() => GameOptions.Step(Option.Windowed, 1, true);

        // Index zero preserves the previous automatic sizing policy.
        public static Vector2Int Size(int index, bool windowed, int width, int height)
        {
            int w = windowed ? Mathf.FloorToInt(width * .92f) : width;
            int h = windowed ? Mathf.Max(1, height - 48) : height;
            int target = index switch { 1 => 720, 2 => 900, 3 => 1080, 4 => 1440, _ => 0 };
            if (target == 0 && !windowed) return new Vector2Int(width,height);
            if (target == 0) target = Mathf.RoundToInt(h * .86f);
            // Preserve the monitor aspect for borderless ultrawide displays.
            float aspect = windowed ? 16f / 9f : width / (float)height;
            h = Mathf.Min(target, h, Mathf.FloorToInt(w / aspect + .001f));
            return new Vector2Int(Mathf.RoundToInt(h * aspect),h);
        }

        public static Vector2Int RequestedSize()
        {
            var info = Screen.mainWindowDisplayInfo;
            int w = info.width > 0 ? info.width : Screen.currentResolution.width;
            int h = info.height > 0 ? info.height : Screen.currentResolution.height;
            if (Windowed && info.workArea.width > 0 && info.workArea.height > 48)
            {
                w = info.workArea.width;
                h = info.workArea.height;
            }
            return Size(GameOptions.Get(Option.Resolution), Windowed, Mathf.Max(320,w), Mathf.Max(180,h));
        }

        public static void ApplySaved()
        {
            if (Application.isEditor) return;
            var size = RequestedSize();
            Screen.SetResolution(size.x, size.y, Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            if (kb.f11Key.wasPressedThisFrame || (alt && kb.enterKey.wasPressedThisFrame))
                Toggle();
        }
    }
}
