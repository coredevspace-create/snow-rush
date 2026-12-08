using NUnit.Framework;
using SnowRush.Player;
using UnityEngine;

namespace SnowRush.Tests
{
    /// <summary>
    /// Tests à lancer dans Unity (Test Runner, EditMode) : les accessoires des riders modélisés par code n'ont que des
    /// normales unitaires. Une seule normale nulle suffit à produire des NaN dans l'éclairage d'URP, que le bloom étale
    /// sur tout l'écran : c'était l'aperçu tout blanc de Braise (revers du bonnet aux normales nulles).
    /// </summary>
    public class AccessoryMeshTests
    {
        [Test]
        public void Beanie_HasOnlyUnitNormals() => AssertUnitNormals(RiderAccessoryMeshes.Beanie());

        [Test]
        public void Backpack_HasOnlyUnitNormals() => AssertUnitNormals(RiderAccessoryMeshes.Backpack());

        private static void AssertUnitNormals(Mesh mesh)
        {
            try
            {
                var normals = mesh.normals;
                Assert.AreEqual(mesh.vertexCount, normals.Length, $"{mesh.name} : une normale par sommet");
                for (int i = 0; i < normals.Length; i++)
                {
                    Vector3 n = normals[i];
                    bool finite = !float.IsNaN(n.x) && !float.IsNaN(n.y) && !float.IsNaN(n.z) &&
                                  !float.IsInfinity(n.x) && !float.IsInfinity(n.y) && !float.IsInfinity(n.z);
                    Assert.IsTrue(finite, $"{mesh.name} : normale {i} invalide ({n})");
                    Assert.AreEqual(1f, n.magnitude, 1e-3f, $"{mesh.name} : normale {i} de longueur {n.magnitude}");
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
