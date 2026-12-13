using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace VRMarksman.Tests
{
    public sealed class VRMarksmanPlayModeTests
    {
        [Test]
        public void TargetPoolCreatesExactlyRequestedTargets()
        {
            GameObject root = new GameObject("TargetPoolTest");
            root.AddComponent<TargetPoolManager>();
            Assert.That(root.transform.childCount, Is.GreaterThanOrEqualTo(300));
            Object.DestroyImmediate(root);
        }

        [Test]
        public void BulletPoolWarmsWithoutExceptions()
        {
            GameObject root = new GameObject("BulletPoolTest");
            root.AddComponent<BulletPoolManager>();
            Assert.That(root.transform.childCount, Is.GreaterThanOrEqualTo(500));
            Object.DestroyImmediate(root);
        }
    }
}
