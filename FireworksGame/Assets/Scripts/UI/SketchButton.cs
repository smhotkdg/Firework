using UnityEngine;
using UnityEngine.UI;

namespace Fireworks
{
    public sealed class SketchButton : Button
    {
        Image mark;
        CanvasGroup opacity;

        Color? focusInk;

        public void FocusInk(Color color)
        {
            focusInk = color;
            UiKit.Pigment(mark, color);
        }

        public void SetLabel(Text label)
        {
            opacity = label.gameObject.AddComponent<CanvasGroup>();
            var bottom = new Vector2(.5f,0);
            mark = UiKit.Img("Pencil", transform, UiKit.Stroke, bottom, bottom, Vector2.up * 3,
                new Vector2(label.rectTransform.sizeDelta.x * .78f, 5), Color.white);
            DoStateTransition(currentSelectionState, true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (!mark) return;
            opacity.alpha = state == SelectionState.Disabled ? .55f : 1;
            mark.color = focusInk ?? (targetGraphic.color.maxColorComponent > .65f ? Color.black : Color.white);
            mark.enabled = state != SelectionState.Disabled && state != SelectionState.Normal;
            mark.rectTransform.localScale = new Vector3(1, state == SelectionState.Pressed ? 1.8f : 1, 1);
        }
    }
}
