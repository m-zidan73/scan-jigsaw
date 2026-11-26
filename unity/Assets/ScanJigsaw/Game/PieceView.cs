using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>One puzzle piece in the scene, with the slot it belongs in and its ghost there.</summary>
    public sealed class PieceView : MonoBehaviour
    {
        public int Id;

        /// <summary>World-space pose of the slot (where the piece snaps to).</summary>
        public Vector3 SlotPosition;
        public Quaternion SlotRotation = Quaternion.identity;

        /// <summary>Bounding radius around the pivot, used for all snap distances.</summary>
        public float Radius;

        /// <summary>Which way the textured front of the piece faces, in piece space (unit; zero if unknown).</summary>
        public Vector3 FrontNormal;

        public bool Placed;
        public MeshRenderer Renderer;
        public MeshCollider Collider;
        public MeshRenderer GhostRenderer;
        public MeshCollider GhostCollider;
    }
}
