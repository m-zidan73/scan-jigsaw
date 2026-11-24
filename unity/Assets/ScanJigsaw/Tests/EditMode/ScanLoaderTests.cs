using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using ScanJigsaw.Core;
using ScanJigsaw.Import;
using UnityEngine;
using UnityEngine.TestTools;

namespace ScanJigsaw.Tests
{
    public class ScanLoaderTests
    {
        static Shader Lit => Shader.Find("Universal Render Pipeline/Lit");

        public static IEnumerator Await<T>(Task<T> task, Action<T> onResult, Action<Exception> onError = null)
        {
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                var e = task.Exception.GetBaseException();
                if (onError == null) throw e;
                onError(e);
            }
            else onResult(task.Result);
        }

        [Test]
        public void EnforceLimit_Over300k_ThrowsExactMessage()
        {
            var e = Assert.Throws<ScanLoadException>(() => ScanLoader.EnforceLimit(300_001));
            Assert.AreEqual("This scan has 300,001 triangles. Please export it at a lower detail (under 300,000).", e.Message);
        }

        [Test]
        public void EnforceLimit_AtLimit_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => ScanLoader.EnforceLimit(300_000));
        }

        [UnityTest]
        public IEnumerator LoadAsync_Obj_FromTempFolder_NormalisesToOneMetre()
        {
            var dir = Path.Combine(Application.temporaryCachePath, "sj_obj_test");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "box.mtl"), "newmtl a\nKd 0.5 0.5 0.5\nmap_Kd missing.png\n");
            File.WriteAllText(Path.Combine(dir, "box.obj"),
                "mtllib box.mtl\nv 0 0 0\nv 4 0 0\nv 4 2 0\nv 0 2 0\nusemtl a\nf 1 2 3 4\n");
            ScanModel model = null;
            yield return Await(ScanLoader.LoadAsync(Path.Combine(dir, "box.obj"), Lit), m => model = m);
            var b = MeshOps.Bounds(model.Mesh);
            Assert.AreEqual(1f, b.size.x, 1e-4f);
            Assert.AreEqual(0f, b.min.y, 1e-4f);
            Assert.AreEqual(model.Mesh.SubmeshCount, model.Materials.Length);
            Assert.AreEqual("box", model.Name);
        }

        [UnityTest]
        public IEnumerator Samples_LoadAndStayUnderLimit()
        {
            var samples = ScanLibrary.ListSamples();
            Assert.GreaterOrEqual(samples.Count, 2);
            foreach (var path in samples)
            {
                ScanModel model = null;
                yield return Await(ScanLoader.LoadAsync(path, Lit), m => model = m);
                var b = MeshOps.Bounds(model.Mesh);
                Assert.LessOrEqual(model.Mesh.TriangleCount, ScanLoader.MaxTriangles, path);
                Assert.AreEqual(1f, Mathf.Max(b.size.x, b.size.y, b.size.z), 1e-3f, path);
                Assert.IsTrue(model.Mesh.HasUvs, path);
                Assert.IsNotNull(model.Materials[0].GetTexture("_BaseMap"), path);
                Debug.Log($"[Samples] {model.Name}: {model.Mesh.TriangleCount} triangles, {model.Mesh.SubmeshCount} submeshes");
            }
        }

        [UnityTest]
        public IEnumerator LoadAsync_UnknownExtension_ThrowsScanLoadException()
        {
            Exception error = null;
            yield return Await(ScanLoader.LoadAsync("C:/nowhere/scan.ply", Lit), _ => { }, e => error = e);
            Assert.IsInstanceOf<ScanLoadException>(error);
        }
    }
}
