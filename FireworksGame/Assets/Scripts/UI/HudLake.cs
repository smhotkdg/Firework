using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        RectTransform lakeLayer, flower;
        Image landing, closing;
        Text cue, lakeTitle;

        void BuildLake()
        {
            var mid = Vector2.one * .5f;
            var zero = Vector2.zero;
            lakeLayer = UiKit.Rect("Lake", root, zero, zero, zero, zero);
            lakeLayer.anchorMax = Vector2.one;
            landing = UiKit.Img("Landing", lakeLayer, UiKit.Ring, zero, mid, zero, zero, Color.white);
            closing = UiKit.Img("Countdown", landing.transform, UiKit.Ring, mid, mid, zero, zero, Color.white);
            var ink = new Color(.105f,.048f,.16f,.92f);
            var plaque = UiKit.Img("Cue", landing.transform, UiKit.Round, mid, mid, zero, new Vector2(196,42), ink, true);
            cue = UiKit.Label("Action", plaque.transform, mid, mid, zero, new Vector2(194,42), 23, TextAnchor.MiddleCenter, UiKit.Cream);
            flower = UiKit.Rect("Falling blossom", lakeLayer, zero, mid, zero, zero);
            UiKit.Img("Halo", flower, UiKit.SoftDot, mid, mid, zero, Vector2.one * 114, new Color(1,.3f,.58f,.76f));
            for (int i = 0; i < 5; i++)
            {
                var rot = Quaternion.Euler(0,0,i*72);
                UiKit.Img("Petal", flower, UiKit.Circle, mid, mid, rot * Vector3.up * 14,
                    new Vector2(19,29), new Color(1,.79f,.89f)).rectTransform.localRotation = rot;
            }
            UiKit.Img("Pollen", flower, UiKit.Circle, mid, mid, zero, Vector2.one * 13, new Color(1,.64f,.2f));
            var foot = new Vector2(.5f,0);
            var bar = UiKit.Img("Lake guide", lakeLayer, UiKit.Round, foot, foot, new Vector2(0,28), new Vector2(708,58), ink, true);
            lakeTitle = UiKit.Label("Guide", bar.transform, mid, mid, zero, new Vector2(690,54), 22, TextAnchor.MiddleCenter, UiKit.Cream);
        }

        public void UpdateLake(GameSim sim, PerfSpace space, double u, double v, bool visible)
        {
            lakeLayer.gameObject.SetActive(visible);
            if (!visible) return;
            var round = sim.Petals;
            long cycle = sim.Tick / PetalRound.Period;
            int left = PetalRound.Center - (int)(sim.Tick % PetalRound.Period);
            double x = PetalRound.U(cycle), y = PetalRound.V(cycle);
            Vector2 At(double a, double b) => Vector2.Scale(space.SkyToViewport(a,b), root.rect.size);
            var pos = At(x,y);
            var size = 2 * (At(x + PetalRound.RadiusU, y + PetalRound.RadiusV) - pos);
            landing.rectTransform.anchoredPosition = pos;
            landing.rectTransform.sizeDelta = size;
            float t = left / 60f;
            flower.anchoredPosition = pos + size.y * new Vector2(.34f * Mathf.Sin(2*t), .88f*t);
            flower.localRotation = Quaternion.Euler(0,0,t*95);
            bool hit = round.LastHit == cycle;
            bool open = round.Open(sim.Tick + Rules.FlightTicks);
            bool aimed = PetalRound.Inside(cycle,u,v);
            bool ready = open && aimed && sim.ManualReady;
            bool flying = false;
            for (int i = 0; i < sim.Pending.Count; i++)
            {
                var shot = sim.Pending[i];
                if (shot.Manual && shot.VolleyIndex == 0 && round.Open(shot.BloomTick) && PetalRound.Inside(cycle,shot.U,shot.V))
                {
                    flying = true;
                    break;
                }
            }
            flower.gameObject.SetActive(!hit && left >= -PetalRound.Margin);
            closing.enabled = left > Rules.FlightTicks + PetalRound.Margin;
            closing.rectTransform.sizeDelta = size * (1 + Mathf.Max(0,left - Rules.FlightTicks - PetalRound.Margin) / 180f);
            closing.color = new Color(1,.86f,.92f,.52f);
            landing.color = ready || hit ? UiKit.Mint : new Color(1,.71f,.85f,.93f);
            ((RectTransform)cue.transform.parent).anchoredPosition = Vector2.down * (size.y*.5f + 33);
            cue.text = hit ? "적중!  환호 ×2" : flying ? "꽃불 상승 중" :
                left < Rules.FlightTicks - PetalRound.Margin ? "다음 꽃 준비" :
                !aimed ? "원 안을 조준" : !sim.ManualReady ? "장전 중" : ready ? "지금 발사!" : "잠시 대기";
            cue.color = landing.color;
            lakeTitle.text = $"벚꽃 호수   ·   적중 {round.Hits}회     |     원이 겹칠 때 발사하면 환호 ×2";
        }
    }
}
