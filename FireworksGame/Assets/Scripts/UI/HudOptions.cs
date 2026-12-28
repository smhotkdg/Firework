using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Fireworks
{
    public sealed partial class Hud
    {
        static readonly Vector2 Center = Vector2.one * .5f;
        readonly Text[] settings = new Text[7];
        readonly RectTransform[] meters = new RectTransform[7];
        Button resumeButton;
        Text sizeHint;
        public event System.Action ResumeRequested;

        void OnDestroy() => GameOptions.Changed -= RefreshSettings;

        void BuildOptions()
        {
            Color paper = Mats.Hex("#FFF1D2"), muted = Mats.Hex("#B5C5D9"), jade = Mats.Hex("#79EACB");
            var panel = UiKit.Img("Pause", pauseShade, UiKit.Round, Center, Center, Vector2.zero,
                new Vector2(1120,760), Mats.Hex("#11192D"), true);
            pausePanel = panel.rectTransform;
            panel.raycastTarget = true;
            void Block(string name, int x, int y, int w, int h, string hex) =>
                UiKit.Img(name,pausePanel,UiKit.Round,Center,Center,new Vector2(x,y),new Vector2(w,h),Mats.Hex(hex),true);
            Text Label(string text, int x, int y, int font, Color color)
            {
                var t = UiKit.Label("Label",pausePanel,Center,Vector2.up*.5f,new Vector2(x,y),
                    new Vector2(380,42),font,TextAnchor.MiddleLeft,color);
                t.text = text;
                return t;
            }
            Button ButtonAt(string name, string caption, int x, int y, int width, int height, Color bg, Color fg, int font = 20)
            {
                var b = UiKit.Btn(name,pausePanel,Center,Center,new Vector2(x,y),new Vector2(width,height),caption,font,out var label);
                b.image.color = bg;
                label.color = fg;
                return b;
            }

            Block("Night sky",-352,0,396,740,"#1D2947");
            DrawFestivalMark(new Vector2(-264,268),81,paper,22);
            DrawFestivalMark(new Vector2(-434,239),47,jade,15);
            Label("F I R E W O R K S",-506,147,17,jade);
            Label("일시정지",-508,91,44,paper);
            string[] actions = { "조준", "발사", "탄종 변경", "불꽃 나무", "감상 모드", "완주 보상" };
            string[] keys = { "마우스  /  L 스틱", "클릭  /  Space  /  A", "휠  /  1 · 2  /  LB · RB", "U  /  Tab  /  X", "H", "N" };
            for (int i = 0; i < actions.Length; i++)
            {
                Label(actions[i],-506,16-40*i,19,muted);
                Label(keys[i],-388,16-40*i,18,paper);
            }
            resumeButton = ButtonAt("Resume","계속하기    Esc",-352,-265,310,60,jade,Mats.Hex("#13273A"),23);
            resumeButton.onClick.AddListener(() => ResumeRequested?.Invoke());
            Label("저장 후 종료    Q",-426,-331,17,muted);

            Label("음향",-98,321,28,paper);
            Label("변경 즉시 저장",375,321,17,muted);
            Label("화면",-98,66,28,paper);
            Block("Separator",207,103,610,2,"#2B3954");
            Block("Footer divider",207,-246,610,2,"#2B3954");
            string[] names = { "전체 음량   M", "효과음", "환경음", "화면 모드   F11", "해상도", "불꽃 밝기", "섬광 감소" };
            int[] rows = { 263,203,143, -6,-66,-126,-186 };
            for (int i=0; i<names.Length; i++)
            {
                Option id = (Option)i;
                int y = rows[i];
                Label(names[i],-98,y,21,muted);
                var pos = new Vector2(320,y);
                settings[i] = UiKit.Label(id.ToString(),pausePanel,Center,Center,pos,new Vector2(244,38),21,TextAnchor.MiddleCenter,paper);
                if (id == Option.Effects || id == Option.Ambience || id == Option.Brightness)
                {
                    var track = UiKit.Img("Track",pausePanel,UiKit.Round,Center,Center,pos+Vector2.down*18,
                        new Vector2(202,5),Mats.Hex("#354361"),true);
                    meters[i] = UiKit.Img("Level",track.transform,UiKit.Round,Vector2.up*.5f,Vector2.up*.5f,
                        Vector2.zero,Vector2.zero,jade,true).rectTransform;
                    settings[i].rectTransform.anchoredPosition += Vector2.up * 6;
                }
                foreach (int step in new[] {-1,1})
                {
                    int delta = step;
                    var b = ButtonAt(id + (step < 0 ? "Prev" : "Next"),step < 0 ? "<" : ">",320+158*step,y,
                        58,46,Mats.Hex("#253653"),jade,25);
                    b.onClick.AddListener(() =>
                    {
                        GameOptions.Step(id, delta, id == Option.Master || id == Option.Windowed ||
                            id == Option.Resolution || id == Option.ReduceFlashes);
                        if ((int)id <= (int)Option.Ambience) AudioDirector.I.Preview(id);
                        EventSystem.current.SetSelectedGameObject(b.gameObject);
                    });
                }
            }
            sizeHint = Label("",298,66,17,muted);
            ButtonAt("DefaultOptions","설정 기본값",-2,-310,200,54,Mats.Hex("#243450"),paper)
                .onClick.AddListener(GameOptions.RestoreDefaults);
            resetButton = ButtonAt("Reset","진행 초기화 · 테스트",382,-310,252,54,Mats.Hex("#30293F"),Mats.Hex("#FFB99E"),18);
            GameOptions.Changed += RefreshSettings;
            RefreshSettings();
        }

        void RefreshSettings()
        {
            settings[(int)Option.Master].text = AudioDirector.MasterName;
            settings[(int)Option.Windowed].text = DisplayMode.Windowed ? "창 모드" : "전체화면";
            int index = GameOptions.Get(Option.Resolution);
            var size = DisplayMode.RequestedSize();
            settings[(int)Option.Resolution].text = index == 0 ? "자동" : new[] {"","720p","900p","1080p","1440p"}[index];
            sizeHint.text = $"출력   {size.x} × {size.y}";
            settings[(int)Option.ReduceFlashes].text = GameOptions.Get(Option.ReduceFlashes) == 1 ? "켜짐" : "꺼짐";
            for (int i=0; i<meters.Length; i++)
            {
                if (!meters[i]) continue;
                int value = GameOptions.Get((Option)i);
                meters[i].sizeDelta = new Vector2(20.2f*value,5);
                settings[i].text = value*10 + "%";
            }
        }

        void DrawFestivalMark(Vector2 origin, float radius, Color color, int rays)
        {
            for (int i=0; i<rays; i++)
            {
                var rotation = Quaternion.Euler(0,0,360f*i/rays);
                Vector2 axis = rotation * Vector3.up;
                float r = radius * (i%2 == 0 ? 1 : .72f);
                UiKit.Img("Ray",pausePanel,null,Center,Center,origin+axis*(r*.59f),
                    new Vector2(2,r*.48f),color).rectTransform.localRotation = rotation;
                UiKit.Img("Spark",pausePanel,UiKit.Circle,Center,Center,origin+axis*r,Vector2.one*5,color);
            }
        }
    }
}
