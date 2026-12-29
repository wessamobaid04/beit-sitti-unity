// زر من أزرار القائمة: بيكبر ويلمع لما تأشر عليه (ماوس أو كيبورد/يد تحكم) وبيبلّغ القائمة.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BeitSitti
{
    public class MenuButton : Selectable, IPointerClickHandler, ISubmitHandler
    {
        public MainMenuCourtyard menu;
        public int index;
        public Image normal, glow;
        public float hoverScale = 1.1f;

        public override void OnPointerEnter(PointerEventData e) { base.OnPointerEnter(e); Select(); if (menu) menu.Hover(index); }
        public override void OnPointerExit(PointerEventData e) { base.OnPointerExit(e); }
        public override void OnSelect(BaseEventData e) { base.OnSelect(e); if (menu) menu.Hover(index); }
        public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); if (menu) menu.Unhover(index); }
        public void OnPointerClick(PointerEventData e) { if (menu) menu.Click(index); }
        public void OnSubmit(BaseEventData e) { if (menu) menu.Click(index); }

        [HideInInspector] public float baseScale = 1f;   // حجم أساسي (لأزرار «تابع/جديدة»)
        public void Apply(float h, float press, float t)
        {
            float s = baseScale * Mathf.Lerp(1f, hoverScale, h) * (1f + 0.06f * press) * (1f + 0.015f * h * Mathf.Sin(t * 4f));
            transform.localScale = Vector3.one * s;
            if (glow) { var c = glow.color; c.a = h; glow.color = c; }
            if (normal) { var c = normal.color; c.a = 1f - 0.85f * h; normal.color = c; }
        }
    }
}
