using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ScanJigsaw.Import
{
    /// <summary>Lists the bundled sample scans in StreamingAssets/Scans (top level and one level of subfolders).</summary>
    public static class ScanLibrary
    {
        static readonly string[] Extensions = { ".glb", ".gltf", ".obj" };

        public static string Folder => Path.Combine(Application.streamingAssetsPath, "Scans");

        public static IReadOnlyList<string> ListSamples()
        {
            var result = new List<string>();
            if (!Directory.Exists(Folder)) return result;
            AddFrom(Folder, result);
            foreach (var sub in Directory.GetDirectories(Folder)) AddFrom(sub, result);
            result.Sort(System.StringComparer.OrdinalIgnoreCase);
            return result;
        }

        static void AddFrom(string dir, List<string> into)
        {
            foreach (var f in Directory.GetFiles(dir))
                if (System.Array.IndexOf(Extensions, Path.GetExtension(f).ToLowerInvariant()) >= 0)
                    into.Add(f);
        }
    }
}
