using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// A small brown strip with a line of text that appears beside a control while the cursor is
    /// over it, so menus can stay short. One shared strip per canvas; it never blocks clicks.
    /// </summary>
    public enum TooltipSide { Left, Above }

    public static class Tooltip
    {
        const float MaxWidth = 460f, Pad = 14f, Gap = 12f;

        static RectTransform _view;
        static Text _label;

        public static bool Visible => _view != null && _view.gameObject.activeSelf;
        public static string Text => _label != null ? _label.text : "";

        /// <summary>Shows <paramref name="text"/> (read when the cursor arrives, so it can change) while the cursor is over <paramref name="target"/>.</summary>
        public static TooltipTrigger Attach(GameObject target, Func<string> text, TooltipSide side = TooltipSide.Left)
        {
            var t = target.AddComponent<TooltipTrigger>();
            t.Text = text;
            t.Side = side;
            return t;
        }

        /// <summary>
        /// Shows the strip with <paramref name="text"/> beside <paramref name="control"/>: to its
        /// left, or to its right when there's no room, so it never covers the control or its
        /// neighbours. Wraps only past <see cref="MaxWidth"/>.
        /// </summary>
        public static void Show(RectTransform control, string text, TooltipSide side = TooltipSide.Left)
        {
            if (string.IsNullOrEmpty(text) || control == null) return;
            var canvas = control.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            if (_view == null || _view.parent != canvas.transform) Build(canvas.transform);

            _label.text = text;
            _label.horizontalOverflow = HorizontalWrapMode.Overflow;
            float width = _label.preferredWidth + 1f;
            float maxInner = MaxWidth - 2f * Pad;
            if (width > maxInner)
            {
                width = maxInner;
                _label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            _label.rectTransform.sizeDelta = new Vector2(width, 0f);
            float height = _label.preferredHeight;
            _view.sizeDelta = new Vector2(width + 2f * Pad, height + 2f * Pad);
            _view.gameObject.SetActive(true);
            _view.SetAsLastSibling();
            PlaceBeside((RectTransform)canvas.transform, control, side);
        }

        public static void Hide()
        {
            if (_view != null) _view.gameObject.SetActive(false);
        }

        static void PlaceBeside(RectTransform area, RectTransform control, TooltipSide side)
        {
            var corners = new Vector3[4];
            control.GetWorldCorners(corners); // bottom-left, top-left, top-right, bottom-right
            Vector2 min = area.InverseTransformPoint(corners[0]), max = area.InverseTransformPoint(corners[2]);
            var half = area.rect.size * 0.5f; // the area's origin is its centre
            var size = _view.sizeDelta;
            if (side == TooltipSide.Above)
            {
                // Centred above the control (for bars along the bottom of the screen).
                _view.pivot = new Vector2(0.5f, 0f);
                float x = Mathf.Clamp((min.x + max.x) * 0.5f, -half.x + size.x * 0.5f, half.x - size.x * 0.5f);
                _view.anchoredPosition = new Vector2(x, Mathf.Min(max.y + Gap, half.y - size.y));
                return;
            }
            float y = Mathf.Clamp((min.y + max.y) * 0.5f, -half.y + size.y * 0.5f, half.y - size.y * 0.5f);
            bool left = min.x - Gap - size.x >= -half.x;
            _view.pivot = new Vector2(left ? 1f : 0f, 0.5f);
            _view.anchoredPosition = new Vector2(left ? min.x - Gap : Mathf.Min(max.x + Gap, half.x - size.x), y);
        }

        static void Build(Transform canvas)
        {
            if (_view != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(_view.gameObject);
                else UnityEngine.Object.DestroyImmediate(_view.gameObject);
            }
            var bg = UiFactory.Panel(canvas, UiFactory.InsetColor, "Tooltip");
            bg.sprite = UiTheme.ButtonShape;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            _view = bg.rectTransform;
            _view.anchorMin = _view.anchorMax = new Vector2(0.5f, 0.5f);
            _view.pivot = new Vector2(0f, 1f);
            _label = UiFactory.Label(_view, "", 20, TextAnchor.UpperLeft);
            var rt = _label.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(Pad, -Pad + 2f);
            _view.gameObject.SetActive(false);
        }
    }

    /// <summary>Shows a <see cref="Tooltip"/> while the cursor is over this control.</summary>
    public sealed class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<string> Text;
        public TooltipSide Side;
        bool _over;

        public void OnPointerEnter(PointerEventData e)
        {
            _over = true;
            Tooltip.Show((RectTransform)transform, Text?.Invoke(), Side);
        }

        public void OnPointerExit(PointerEventData e)
        {
            _over = false;
            Tooltip.Hide();
        }

        void OnDisable()
        {
            if (_over) Tooltip.Hide();
            _over = false;
        }
    }
}
