using UnityEngine;

namespace Fireworks
{
    public enum Option { Master, Effects, Ambience, Windowed, Resolution, Brightness, ReduceFlashes }

    // Keep the original master mix and window-mode keys across upgrades.
    public static class GameOptions
    {
        public static readonly bool Checking = Application.isBatchMode && FestivalSave.Playtest &&
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fwoptionscheck") >= 0;
        static readonly string[] Keys = { "Fireworks.Volume", "fw.effects", "fw.ambience", "fw.display.windowed",
            "fw.display.resolution", "fw.brightness", "fw.reduceFlashes" };
        static readonly int[] Defaults = { 2, 10, 10, 0, 0, 10, 0 };
        static readonly int[] Maximum = { 3, 10, 10, 1, 4, 10, 1 };
        static readonly int[] Values = new int[Keys.Length];
        public static event System.Action Changed;

        static string Key(int i) => Checking ? "QA.Options." + Keys[i] : Keys[i];
        public static int Get(Option id) => Values[(int)id];
        public static int Max(Option id) => Maximum[(int)id];
        public static int Limit(Option id, int value) => Mathf.Clamp(value, id == Option.Brightness ? 3 : 0, Max(id));
        public static float Gain(Option id) => Get(id) / 10f;

        public static void Load()
        {
            for (int i = 0; i < Keys.Length; i++)
                Values[i] = Limit((Option)i, PlayerPrefs.GetInt(Key(i), Defaults[i]));
        }

        public static void Step(Option id, int delta, bool wrap = false)
        {
            int value = Get(id) + delta;
            if (wrap) value = (value + Max(id) + 1) % (Max(id) + 1);
            Values[(int)id] = Limit(id, value);
            PlayerPrefs.SetInt(Key((int)id), Get(id));
            Apply(id == Option.Windowed || id == Option.Resolution);
        }

        public static void RestoreDefaults()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                Values[i] = Defaults[i];
                PlayerPrefs.DeleteKey(Key(i));
            }
            Apply(true);
        }

        static void Apply(bool display)
        {
            PlayerPrefs.Save();
            if (display) DisplayMode.ApplySaved();
            Changed?.Invoke();
        }
    }
}
