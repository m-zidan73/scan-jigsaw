using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScanJigsaw.Game
{
    /// <summary>
    /// Everything needed to resume a puzzle: which scan (and how it was turned upright), the cut
    /// settings (the cut is deterministic for a seed), progress, and where every loose piece lies.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        [Serializable]
        public struct PiecePose
        {
            public int Id;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        public int Version = 1;
        public string ScanPath;
        /// <summary>Rotate-90° steps applied on the setup screen, in order (0 = X, 2 = Z).</summary>
        public List<int> Rotations = new();
        public int PieceCount;
        public int Level;
        public int Seed;
        public float ElapsedSeconds;
        public int HintsUsed;
        public float HintPenaltySeconds;
        public int WrongDrops;
        public int BestStreak;
        public bool GhostVisible;
        public List<int> PlacedIds = new();
        public List<PiecePose> Loose = new();

        public string ToJson() => JsonUtility.ToJson(this);

        public static SaveData FromJson(string json) => string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);

        /// <summary>For the Continue button, e.g. "marble bust 01 · 12 / 25 placed · 03:20".</summary>
        public string Summary()
        {
            string name = Path.GetFileNameWithoutExtension(ScanPath ?? "");
            if (name == "scene" || name == "model") name = Path.GetFileName(Path.GetDirectoryName(ScanPath ?? "")) ?? name;
            int s = Mathf.FloorToInt(ElapsedSeconds);
            return $"{name.Replace('_', ' ')} · {PlacedIds.Count} / {PieceCount} placed · {s / 60:00}:{s % 60:00}";
        }
    }

    /// <summary>One save slot on disk (JSON in the persistent data folder).</summary>
    public static class SaveStore
    {
        /// <summary>Tests point this elsewhere.</summary>
        public static string PathOverride;

        public static string FilePath => PathOverride ?? Path.Combine(Application.persistentDataPath, "scanjigsaw-save.json");

        public static bool Exists => File.Exists(FilePath);

        public static void Write(SaveData data) => File.WriteAllText(FilePath, data.ToJson());

        public static SaveData Read()
        {
            try { return Exists ? SaveData.FromJson(File.ReadAllText(FilePath)) : null; }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] couldn't read the save: " + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (Exists) File.Delete(FilePath);
        }
    }
}
