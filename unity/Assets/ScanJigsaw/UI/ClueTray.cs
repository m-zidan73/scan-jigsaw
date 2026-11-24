using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.UI
{
    /// <summary>The four clue cards, stacked at the left edge. Toggle shows or hides them all.</summary>
    public sealed class ClueTray : MonoBehaviour
    {
        static readonly string[] Titles = { "Front", "Right", "Back", "Left" };
        readonly List<ClueCard> _cards = new();

        public bool Visible { get; private set; }

        public void Init(Texture2D[] clues)
        {
            foreach (var c in _cards) if (c != null) Destroy(c.gameObject);
            _cards.Clear();
            if (clues == null) return;
            for (int i = 0; i < clues.Length; i++)
            {
                var pos = new Vector2(24f + (i % 2) * (ClueCard.BaseSize + 16f), -110f - (i / 2) * (ClueCard.BaseSize + 52f));
                _cards.Add(ClueCard.Create(transform, clues[i], pos, Titles[i % Titles.Length]));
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
