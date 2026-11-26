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

        /// <summary>Which axes a held piece may turn around (set on the setup screen).</summary>
        public RotationLevel Rotation = RotationLevel.Easy;

        /// <summary>Direction from the table toward the opening camera; scattered pieces face their front this way (zero = no preference).</summary>
        public Vector3 ToCamera;

        /// <summary>Ids of the pieces on the scan's open border (see EdgeFinder); empty for a closed scan.</summary>
        public System.Collections.Generic.List<int> EdgePieceIds = new();

        /// <summary>True when the scan stands on scanned ground (see FloorFinder).</summary>
        public bool HasFloor;
        /// <summary>Ground pieces on the floor's outer edge; the Edges hint uses these when there is a floor.</summary>
        public List<int> FloorRimIds = new();

        /// <summary>Base pieces laid in a row at the front of the table as a starting point (see StarterPieces).</summary>
        public List<int> StarterIds = new();

        /// <summary>What the Edges hint lights up from: the floor's rim when there is a floor, else the scan's open edge.</summary>
        public List<int> EdgeHintIds => HasFloor && FloorRimIds.Count > 0 ? FloorRimIds : EdgePieceIds;

        /// <summary>Four views of the finished model, captured before the pieces are scattered.</summary>
        public Texture2D[] Clues;
        /// <summary>Card title for each clue photo (same order as <see cref="Clues"/>).</summary>
        public string[] ClueTitles;

        /// <summary>False when the clue photos were handed on to a restarted session.</summary>
        public bool OwnsClues = true;

        public IReadOnlyList<PieceView> Pieces => PieceList;
        public int Total => PieceList.Count;
        public int PlacedCount { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public bool Completed => Total > 0 && PlacedCount == Total;
        public bool Paused { get; set; }

        /// <summary>The practice puzzle: never saved, no hint time penalty, no timer shown.</summary>
        public bool Tutorial;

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

        public void MarkPlaced(PieceView p, Vector3 contactPoint) => MarkPlaced(p, contactPoint, notify: true);

        /// <summary>Puts a piece in its slot. With <paramref name="notify"/> off (restoring a save) no ripple, sound or win fires.</summary>
        public void MarkPlaced(PieceView p, Vector3 contactPoint, bool notify)
        {
            if (p.Placed) return;
            p.Placed = true;
            p.transform.SetPositionAndRotation(p.SlotPosition, p.SlotRotation);
            p.gameObject.layer = Layers.Placed;
            ScanJigsaw.FX.GlowDriver.SetPlaced(p.Renderer, true);
            if (p.GhostRenderer != null) p.GhostRenderer.gameObject.SetActive(false);
            PlacedCount++;
            if (!notify) return;
            PiecePlaced?.Invoke(p, contactPoint);
            if (Completed) CompletedEvent?.Invoke();
        }

        /// <summary>Runtime meshes and textures aren't collected by Unity on their own; free them with the puzzle.</summary>
        void OnDestroy()
        {
            foreach (var p in PieceList)
            {
                if (p == null) continue;
                var mf = p.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                if (p.GhostRenderer != null)
                {
                    var gf = p.GhostRenderer.GetComponent<MeshFilter>();
                    if (gf != null && gf.sharedMesh != null) Destroy(gf.sharedMesh);
                }
            }
            if (OwnsClues && Clues != null)
                foreach (var t in Clues) if (t != null) Destroy(t);
        }

        void Update()
        {
            if (!Paused && !Completed && Total > 0) ElapsedSeconds += Time.deltaTime;
        }

        // ---- Hint levels: hint count and time penalty ----------------------------------------

        /// <summary>How many times the Hint button gave a hint in this puzzle.</summary>
        public int HintsUsed;

        /// <summary>Seconds that hints added to the timer. Already included in <see cref="ElapsedSeconds"/>.</summary>
        public float HintPenaltySeconds { get; private set; }

        /// <summary>Counts one hint and adds its time penalty to the timer.</summary>
        public void AddHint(float penaltySeconds)
        {
            HintsUsed++;
            if (Tutorial) return;
            HintPenaltySeconds += penaltySeconds;
            ElapsedSeconds += penaltySeconds;
        }

        /// <summary>Restores the timer and counters from a save.</summary>
        public void Restore(float elapsedSeconds, int hintsUsed, float hintPenaltySeconds, int wrongDrops, int bestStreak)
        {
            ElapsedSeconds = elapsedSeconds;
            HintsUsed = hintsUsed;
            HintPenaltySeconds = hintPenaltySeconds;
            WrongDrops = wrongDrops;
            BestStreak = bestStreak;
        }

        // ---- wrong-spot wobble ----
        /// <summary>Drops right by the slot but turned the wrong way (each one wobbles). For a later star rating.</summary>
        public int WrongDrops;

        // Snap combo: the longest run of snaps in a row in this puzzle (set by SnapCombo).
        public int BestStreak;
    }
}
