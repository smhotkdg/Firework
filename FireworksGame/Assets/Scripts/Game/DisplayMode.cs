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
        const string Key = "fw.display.windowed";

        static bool? wanted;
        /// <summary>요청한 모드 (실제 전환은 다음 프레임에 일어난다).</summary>
        public static bool Windowed => wanted ?? Screen.fullScreenMode == FullScreenMode.Windowed;
        public static event System.Action Changed;

        public static void ApplySaved()
        {
            Apply(PlayerPrefs.GetInt(Key, 0) == 1, false);
        }

        public static void Toggle() => Apply(!Windowed, true);

        public static void Apply(bool windowed, bool save)
        {
            wanted = windowed;
            var info = Screen.mainWindowDisplayInfo;
            int dw = info.width > 0 ? info.width : Screen.currentResolution.width;
            int dh = info.height > 0 ? info.height : Screen.currentResolution.height;
            if (!windowed)
            {
                Screen.SetResolution(dw, dh, FullScreenMode.FullScreenWindow);
            }
            else
            {
                // 작업 영역(작업 표시줄 제외) 안에 제목 표시줄까지 들어오도록 여유를 둔다
                var wa = info.workArea;
                int aw = wa.width > 0 ? wa.width : dw;
                int ah = wa.height > 0 ? wa.height : dh;
                int h = Mathf.RoundToInt((ah - 48) * 0.86f);
                int w = Mathf.RoundToInt(h * 16f / 9f);
                if (w > aw * 0.92f)
                {
                    w = Mathf.RoundToInt(aw * 0.92f);
                    h = Mathf.RoundToInt(w * 9f / 16f);
                }
                Screen.SetResolution(w, h, FullScreenMode.Windowed);
            }
            if (save)
            {
                PlayerPrefs.SetInt(Key, windowed ? 1 : 0);
                PlayerPrefs.Save();
            }
            Changed?.Invoke();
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
