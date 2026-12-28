using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed partial class Hud
    {
        Button retrySave;

        public void SaveWarning(bool failed, Action retry)
        {
            if (failed && retrySave == null)
            {
                var top = new Vector2(.5f,1);
                retrySave = UiKit.Btn("RetrySave", root, top, top, new Vector2(0,-82),
                    new Vector2(516,48), "저장 실패  ·  디스크 확인 후 여기를 눌러 다시 저장", 18, out var label);
                label.color = new Color(1,.72f,.55f);
                retrySave.onClick.AddListener(() => retry());
            }
            if (retrySave != null)
            {
                retrySave.gameObject.SetActive(failed);
                if (failed) retrySave.transform.SetAsLastSibling();
            }
        }

        public void ShowRecovery(SaveReview review, Action reload)
        {
            // All exits from this screen reload the scene or close the game.
            foreach (Transform child in root) child.gameObject.SetActive(false);
            var mid = Vector2.one * .5f;
            var veil = UiKit.Img("Recovery",root,null,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero,new Color(.02f,.03f,.09f,.72f));
            veil.rectTransform.anchorMax = Vector2.one;
            veil.raycastTarget = true;
            var panel = UiKit.Img("Save panel",veil.transform,UiKit.Round,mid,mid,Vector2.zero,
                new Vector2(800,426),Mats.Hex("#151C36"),true).transform;
            Text Line(string id, int y, int font, Color color) =>
                UiKit.Label(id,panel,mid,mid,new Vector2(0,y),new Vector2(760,100),font,TextAnchor.MiddleCenter,color);
            Line("Heading",158,20,UiKit.Mint).text = "FIREWORKS     /     저장 데이터";
            var title = Line("Title",96,31,UiKit.Cream);
            var detail = Line("Detail",9,21,UiKit.Cream);
            var note = Line("Status",-68,17,new Color(.77f,.82f,.96f));
            note.text = "자동 저장을 멈췄습니다. 종료하면 파일은 그대로 유지됩니다.";
            bool recover = review.State == SaveReview.Status.Recoverable;
            bool damaged = review.State == SaveReview.Status.Damaged;
            if (recover)
            {
                var data = review.Data;
                title.text = "이 기록에서 이어갈까요?";
                string source = review.Source == ".bak" ? "백업" : "임시 저장";
                string when = data.utc > 0 ? new DateTime(data.utc,DateTimeKind.Utc).ToLocalTime().ToString("yyyy.MM.dd  HH:mm") : "시간 미상";
                string state = data.final ? "완주" : data.pendingNight.Night != 0 ? "정산 보상 대기" :
                    data.pendingForms?.Length > 0 ? "진화 보상 대기" : "공연 중";
                detail.text = $"{source}   ·   {when}\n{data.night}번째 밤    /    {UiKit.Num(data.gold)}금    /    {state}";
                note.text = "기본 저장을 읽지 못했습니다. 복구 시 기존 파일을 따로 보관합니다.";
            }
            else if (damaged)
            {
                title.text = "사용할 수 있는 저장이 없습니다";
                detail.text = "저장 폴더에서 다른 백업을 확인한 뒤 다시 읽어 주세요.\n첫날부터 시작하면 기존 파일을 별도로 보관합니다.";
            }
            else
            {
                bool version = review.State == SaveReview.Status.Unsupported;
                title.text = version ? "지원하지 않는 저장 버전입니다" : "저장 파일에 접근할 수 없습니다";
                detail.text = version ? "이 기록을 만든 버전에서 열어 주세요." : "다른 실행 창을 닫고 폴더 접근 권한을 확인해 주세요.";
            }
            Button Option(string id, int x, string label) => UiKit.Btn(id,panel,mid,mid,new Vector2(x - (recover || damaged ? 0 : 95),-145),
                new Vector2(174,58),label,18,out _);
            Option("QuitRecovery",285,"종료").onClick.AddListener(() => Application.Quit());
            Option("RetryLoad",95,"다시 읽기").onClick.AddListener(() => reload());
            Option("OpenFolder",-95,"저장 폴더").onClick.AddListener(() =>
                Application.OpenURL(new Uri(System.IO.Path.GetDirectoryName(FestivalSave.FileName) + "/").AbsoluteUri));
            if (!recover && !damaged) return;
            var apply = Option("ApplyRecovery",-285,recover ? "복구 후 이어하기" : "첫날부터 시작");
            apply.image.color = Mats.Hex("#28605E");
            bool confirmed = false;
            apply.onClick.AddListener(() =>
            {
                if (damaged && !confirmed)
                {
                    confirmed = true;
                    title.text = "첫날부터 다시 시작할까요?";
                    apply.GetComponentInChildren<Text>().text = "새 저장 확정";
                    return;
                }
                try
                {
                    review.Apply();
                    apply.interactable = false;
                    reload();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(ex);
                    note.text = "복구 실패  ·  저장 공간과 파일을 확인하고 다시 읽어 주세요.";
                    apply.interactable = false;
                }
            });
        }
    }
}
