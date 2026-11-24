using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>State of one puzzle being solved: its pieces, progress, time and the ghost setting.</summary>
    public sealed class PuzzleSession : MonoBehaviour
    {
        static readonly int VisibleId = Shader.PropertyToID("_Visible");

        public List<PieceView> PieceList = new();
        public Transform StandTop;
        public Bounds ModelBounds;
        public Material GhostMaterial;
        public float StandRadius = 0.7f;

        /// <summary>Four views of the finished model, captured before the pieces are scattered.</summary>
        public Texture2D[] Clues;

        public IReadOnlyList<PieceView> Pieces => PieceList;
        public int Total => PieceList.Count;
        public int PlacedCount { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public bool Completed => Total > 0 && PlacedCount == Total;
        public bool Paused { get; set; }

        public event Action<PieceView, Vector3> PiecePlaced;
        public event Action CompletedEvent;

        bool _ghostVisible = true;

        /// <summary>
        /// Shows or hides the ghost. Hidden ghosts still catch raycasts, so held pieces can
        /// still ride on the model's shape and reach high slots.
        /// </summary>
        public bool GhostVisible
        {
            get => _ghostVisible;
            set
            {
                _ghostVisible = value;
                if (GhostMaterial != null) GhostMaterial.SetFloat(VisibleId, value ? 1f : 0f);
            }
        }

        public void MarkPlaced(PieceView p, Vector3 contactPoint)
        {
            if (p.Placed) return;
            p.Placed = true;
            p.transform.SetPositionAndRotation(p.SlotPosition, p.SlotRotation);
            p.gameObject.layer = Layers.Placed;
            ScanJigsaw.FX.GlowDriver.SetPlaced(p.Renderer, true);
            if (p.GhostRenderer != null) p.GhostRenderer.gameObject.SetActive(false);
            PlacedCount++;
            PiecePlaced?.Invoke(p, contactPoint);
            if (Completed) CompletedEvent?.Invoke();
        }

        void Update()
        {
            if (!Paused && !Completed && Total > 0) ElapsedSeconds += Time.deltaTime;
        }
    }
}
