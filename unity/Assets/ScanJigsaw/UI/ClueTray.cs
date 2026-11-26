using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.UI
{
    /// <summary>The clue cards (3 to 5), stacked in two columns at the left edge. Toggle shows or hides them all.</summary>
    public sealed class ClueTray : MonoBehaviour
    {
        readonly List<ClueCard> _cards = new();

        public bool Visible { get; private set; }

        public void Init(Texture2D[] clues, string[] titles = null)
        {
            foreach (var c in _cards) if (c != null) Destroy(c.gameObject);
            _cards.Clear();
            if (clues == null) return;
            for (int i = 0; i < clues.Length; i++)
            {
                var pos = new Vector2(24f + (i % 2) * (ClueCard.BaseSize + 16f), -110f - (i / 2) * (ClueCard.BaseSize + 52f));
                _cards.Add(ClueCard.Create(transform, clues[i], pos, titles != null && i < titles.Length ? titles[i] : "View " + (i + 1)));
            }
            SetVisible(false);
        }

        public void Toggle() => SetVisible(!Visible);

        public void SetVisible(bool visible)
        {
            Visible = visible;
            foreach (var c in _cards) if (c != null) c.gameObject.SetActive(visible);
        }
    }
}
