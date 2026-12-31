using UnityEngine;
using UnityEngine.InputSystem;

namespace Fireworks
{
    public sealed partial class GameController
    {
        // Only the renderer runs this show. No shots enter the economy or chain queue.
        public bool FinalePlaying { get; private set; }
        float showTime;
        int launched, opened;
        const int ShowId = 170000000;
        const float Flight = 0.82f;
        const float Duration = 10.5f;
        readonly System.Collections.Generic.List<Cue> program = new System.Collections.Generic.List<Cue>();

        struct Cue
        {
            public float time, u, v, radius;
            public PathStyle style;
            public ShellType shell;
            public Motif motif;
        }

        void ShowCompletion()
        {
            if (!Sim.FinalCleared || FinalePlaying || !saveEnabled) return;
            hud.ShowLegacy(Sim.Eco, StartFestival, Sim.FinaleReward, Sim.FinaleStyle);
        }

        void BeginFinale()
        {
            if (!Sim.FinalCleared || FinalePlaying || paused || hud.PickOpen) return;
            StopAllCoroutines();
            Time.timeScale = 1f;
            fireBuffer = acc = showTime = 0;
            launched = opened = 0;
            FinalePlaying = true;
            var style = Sim.FinaleStyle;
            program.Clear();
            void Add(float time, float u, float v, float radius, PathStyle path, ShellType shell, Motif motif = Motif.None)
            {
                program.Add(new Cue { time = time, u = u, v = v, radius = radius, style = path, shell = shell, motif = motif });
            }

            // The opening pair mirrors the two guests. The centre quotes the player's collection.
            Add(0.35f, 0.26f, 0.45f, 0.13f, PathStyle.None, ShellType.Red);
            Add(0.58f, 0.74f, 0.45f, 0.13f, PathStyle.None, ShellType.Cyan);
            var book = Sim.ShowList();
            Add(1.55f, 0.5f, 0.59f, 0.22f, PathStyle.None, ShellType.Red, book.Count > 0 ? book[0] : Motif.Star);

            var color = style == PathStyle.Orbit ? ShellType.Cyan :
                style == PathStyle.Rain ? ShellType.Purple : style == PathStyle.Gold ? ShellType.Gold : ShellType.Red;
            for (int i = 0; i < 7; i++)
            {
                float x = i / 6f;
                if (style == PathStyle.Orbit)
                {
                    float a = Mathf.PI * 2 * i / 7;
                    Add(2.85f + i * 0.32f, 0.5f + 0.32f * Mathf.Cos(a),
                        0.5f + 0.27f * Mathf.Sin(a), 0.118f, style, color);
                }
                else if (style == PathStyle.Rain)
                    Add(2.95f + i * 0.28f, 0.12f + 0.76f*x, 0.78f - 0.24f*x, 0.16f, style, color);
                else
                {
                    int side = i % 2 == 0 ? -1 : 1;
                    Add(2.9f + i * 0.32f, 0.5f + side * (3 - i/2) * 0.117f,
                        0.27f + 0.14f * (i/2), 0.133f, style, color);
                }
            }
            if(Sim.Eco.Enabled(UpgradeId.MySky))
            {
                int index=0;
                foreach(var mark in Sim.Eco.Spring.decor)
                    Add(5.12f+.17f*index++,(float)mark.x,(float)mark.y,.14f,style,ShellType.Pink,Motif.Star);
            }
            Add(6.02f, 0.18f, 0.43f, 0.19f, style, color);
            Add(6.08f, 0.82f, 0.43f, 0.19f, style, color);
            Add(6.38f, 0.34f, 0.25f, 0.11f, PathStyle.None, ShellType.Red);
            Add(6.44f, 0.66f, 0.25f, 0.11f, PathStyle.None, ShellType.Cyan);
            Add(6.72f, 0.5f, 0.59f, 0.28f, style, color);
            hud.StartFinale(Economy.StyleName(style));
            foreach (var kid in kids) { kid.StandUp(); kid.Cheering = true; }
        }

        void UpdateFinale()
        {
            var kb = Keyboard.current;
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) ||
                (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame))
            { EndFinale(); return; }
            if (kb != null && kb.mKey.wasPressedThisFrame) sfx.CycleVolume();
            showTime += Time.deltaTime;
            while (launched < program.Count && program[launched].time <= showTime)
            {
                var c = program[launched];
                Vector3 point = Perf.SkyToWorld(c.u, c.v, PerfSpace.DepthFor(launched));
                launcher.SetAim(point);
                launcher.Fire();
                fx.SpawnRocket(ShowId + launched, launcher.Mouth, point, Flight, ShellDefs.MainColor(c.shell), launched * 97);
                sfx.PlayLaunch(c.u*2 - 1);
                launched++;
            }
            while (opened < launched && program[opened].time + Flight <= showTime)
            {
                var c = program[opened];
                float depth = PerfSpace.DepthFor(opened);
                var point = Perf.SkyToWorld(c.u, c.v, depth);
                bool last = opened == program.Count - 1;
                var look = new BurstLook { Rays = c.motif == Motif.None ? 12 : 0, Petals = 5, Radius = 4,
                    Growth = last ? 1 : 0.6f, Trail = 2, Layer2 = last, Style = c.style,
                    Willow = c.style == PathStyle.Rain, Glitter = c.style == PathStyle.Gold, M1 = c.motif };
                fx.RemoveRocket(ShowId + opened);
                fx.SpawnBurst(c.shell, point, Perf.VToWorld(c.radius, depth), look, 67 + 997*opened);
                sfx.PlayBoom(c.u*2 - 1, (point - cam.transform.position).magnitude, look.Growth, true);
                crowd.Watch(point, true, last ? 5 : 1);
                foreach (var kid in kids) { kid.LookAt(point); kid.React(last ? 2 : 1, c.u > 0.5f); }
                if(last && Sim.Eco.Enabled(UpgradeId.TitleArt))hud.Banner(Sim.Eco.Spring.title,"축제의 이름",UiKit.Cream,2);
                if (last) { sfx.PlayCheer(-0.55f, 1f); sfx.PlayCheer(0.55f, 1f); }
                opened++;
            }
            if (showTime >= Duration) EndFinale();
        }

        void EndFinale()
        {
            if (!FinalePlaying) return;
            for (int i = opened; i < launched; i++) fx.RemoveRocket(ShowId+i);
            FinalePlaying = false;
            hud.EndFinale();
            ShowCompletion();
        }
    }
}
