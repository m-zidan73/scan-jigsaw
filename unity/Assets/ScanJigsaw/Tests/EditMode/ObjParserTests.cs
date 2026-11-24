using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ScanJigsaw.Import;

namespace ScanJigsaw.Tests
{
    public class ObjParserTests
    {
        static readonly string Base = Path.Combine("C:", "scans", "rock");

        static System.Func<string, string> Files(Dictionary<string, string> files) =>
            path => files.TryGetValue(Path.GetFileName(path), out var text) ? text : null;

        [Test]
        public void Parse_TrianglesAndQuads_Triangulated()
        {
            const string obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nf 1 2 3 4\nf 1 2 3\n";
            var r = ObjParser.Parse(obj, Base, Files(new()));
            Assert.AreEqual(3, r.Mesh.TriangleCount);
        }

        [Test]
        public void Parse_NegativeIndices()
        {
            const string obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nf -3 -2 -1\n";
            var r = ObjParser.Parse(obj, Base, Files(new()));
            Assert.AreEqual(1, r.Mesh.TriangleCount);
            Assert.AreEqual(UnityEngine.Vector3.right, r.Mesh.Positions[r.Mesh.Triangles[1]]);
        }

        [Test]
        public void Parse_UsemtlCreatesSubmeshes()
        {
            const string obj = "mtllib m.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nusemtl a\nf 1 2 3\nusemtl b\nf 1 3 4\nf 2 3 4\n";
            const string mtl = "newmtl a\nKd 1 0 0\nnewmtl b\nKd 0 1 0\n";
            var r = ObjParser.Parse(obj, Base, Files(new() { ["m.mtl"] = mtl }));
            Assert.AreEqual(2, r.Mesh.SubmeshCount);
            CollectionAssert.AreEqual(new[] { 0, 1, 1 }, r.Mesh.TriangleSubmesh);
            Assert.AreEqual("a", r.Materials[0].Name);
            Assert.AreEqual(UnityEngine.Color.green, r.Materials[1].Diffuse);
        }

        [Test]
        public void Parse_MtlDiffuseTexture_ResolvedRelative()
        {
            var tex = Path.Combine(Path.GetTempPath(), "sj_tex_test.png");
            File.WriteAllBytes(tex, new byte[] { 1 });
            try
            {
                string obj = "mtllib m.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nvt 0 0\nvt 1 0\nvt 1 1\nusemtl a\nf 1/1 2/2 3/3\n";
                const string mtl = "newmtl a\nmap_Kd sj_tex_test.png\n";
                var r = ObjParser.Parse(obj, Path.GetTempPath(), Files(new() { ["m.mtl"] = mtl }));
                Assert.AreEqual(Path.GetFullPath(tex), r.Materials[0].DiffuseTexturePath);
                Assert.AreEqual(3, r.Mesh.Uvs.Count);
            }
            finally { File.Delete(tex); }
        }

        [Test]
        public void Parse_MissingTexture_StillLoads()
        {
            const string obj = "mtllib m.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nusemtl a\nf 1 2 3\n";
            const string mtl = "newmtl a\nmap_Kd does_not_exist.jpg\n";
            var r = ObjParser.Parse(obj, Base, Files(new() { ["m.mtl"] = mtl }));
            Assert.IsNull(r.Materials[0].DiffuseTexturePath);
            Assert.AreEqual(1, r.Mesh.TriangleCount);
        }

        [Test]
        public void Parse_NoUvs_StillLoads()
        {
            const string obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nf 1//1 2//1 3//1\n";
            var r = ObjParser.Parse(obj, Base, Files(new()));
            Assert.AreEqual(0, r.Mesh.Uvs.Count);
            Assert.AreEqual(3, r.Mesh.Normals.Count);
            Assert.AreEqual(1, r.Mesh.SubmeshCount);
            Assert.AreEqual(1, r.Materials.Count);
        }
    }
}
