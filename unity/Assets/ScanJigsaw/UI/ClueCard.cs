using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScanJigsaw.UI
{
    /// <summary>
    /// One clue photo. Drag it anywhere on screen; click it to enlarge or shrink; scroll over it to
    /// zoom the photo in and out around the cursor (the camera doesn't move meanwhile); × hides it.
    /// </summary>
    public sealed class ClueCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IScrollHandler
    {
        public const float BaseSize = 260f;

        RectTransform _rt;
        RectTransform _canvasRect;
        Canvas _canvas;
        bool _dragging;
        bool _big;
        RawImage _photo;
        float _zoom = 1f;
        const float ZoomStep = 1.25f;

        public static ClueCard Create(Transform parent, Texture2D texture, Vector2 startPos, string title)
        {
            var frame = UiFactory.Panel(parent, UiFactory.PanelColor, "Clue " + title);
            UiFactory.Place(frame.rectTransform, new Vector2(0f, 1f), startPos, new Vector2(BaseSize, BaseSize + 34f));

            var image = UiFactory.Rect(frame.transform, "Photo").gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var irt = image.rectTransform;
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(6f, 6f);
            irt.offsetMax = new Vector2(-6f, -34f);

            var label = UiFactory.Label(frame.transform, title, 20, TextAnchor.MiddleLeft);
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.offsetMin = new Vector2(10f, -32f);
            lrt.offsetMax = new Vector2(-40f, 0f);

            var card = frame.gameObject.AddComponent<ClueCard>();
            card._photo = image;
            var close = UiFactory.Button(frame.transform, "×", () => card.gameObject.SetActive(false), 24);
            UiFactory.Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(26f, 26f));
            return card;
        }

        void Awake()
        {
            _rt = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
            _canvasRect = (RectTransform)_canvas.transform;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            _dragging = true;
            transform.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData e)
        {
            _rt.anchoredPosition += e.delta / _canvas.scaleFactor;
            ClampToScreen();
        }

        public void OnEndDrag(PointerEventData e) => _dragging = false;

        public void OnPointerClick(PointerEventData e)
        {
            if (_dragging || e.dragging) return;
            _big = !_big;
            _rt.localScale = Vector3.one * (_big ? 2f : 1f);
            transform.SetAsLastSibling();
            ClampToScreen();
        }

        public void OnScroll(PointerEventData e)
        {
            if (_photo == null || e.scrollDelta.y == 0f) return;
            var prt = _photo.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(prt, e.position, e.pressEventCamera, out var local)) return;
            var r = prt.rect;
            var cursor01 = new Vector2(Mathf.InverseLerp(r.xMin, r.xMax, local.x), Mathf.InverseLerp(r.yMin, r.yMax, local.y));
            _zoom = ClueZoom.ClampZoom(_zoom * (e.scrollDelta.y > 0f ? ZoomStep : 1f / ZoomStep));
            _photo.uvRect = ClueZoom.Zoom(_photo.uvRect, _zoom, cursor01);
        }

        void ClampToScreen()
        {
            // Anchored at the top-left corner of the screen, pivot top-left.
            var size = _rt.sizeDelta * _rt.localScale.x;
            var area = _canvasRect.rect.size;
            var p = _rt.anchoredPosition;
            p.x = Mathf.Clamp(p.x, 0f, Mathf.Max(0f, area.x - size.x));
            p.y = Mathf.Clamp(p.y, -Mathf.Max(0f, area.y - size.y), 0f);
            _rt.anchoredPosition = p;
        }
    }
}
