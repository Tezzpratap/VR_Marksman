using NUnit.Framework;
using UnityEngine;

namespace VRMarksman.Tests
{
    public sealed class PoolTests
    {
        [Test]
        public void PoolReturnsUnusedItem()
        {
            ObjectPool<Object> pool = new ObjectPool<Object>(2, () => new Object());
            Assert.That(pool.TryGet(out Object first), Is.True);
            pool.Return(first);
            Assert.That(pool.TryGet(out Object second), Is.True);
            Assert.That(second, Is.Not.Null);
        }
    }

    public sealed class BallisticsTests
    {
        [Test]
        public void BallisticsApplyGravityAndWind()
        {
            Vector3 velocity = BallisticsMath.CalculateVelocity(Vector3.forward * 100f, new Vector3(1f, 0f, 0f), 0.1f);
            Assert.That(velocity.y, Is.LessThan(0f));
            Assert.That(velocity.x, Is.GreaterThan(0f));
        }

        [Test]
        public void GlassKeepsMostDamage()
        {
            float damage = BallisticsMath.DamageAfterSurface(100f, SurfaceBehavior.SurfaceType.Glass, false);
            Assert.That(damage, Is.EqualTo(95f).Within(0.001f));
        }
    }

    public sealed class FireModeTests
    {
        [Test]
        public void SemiModeOnlyFiresOneShotPerCall()
        {
            FireModeStateMachine machine = new FireModeStateMachine(FireMode.Semi, 600f, 1, 10);
            Assert.That(machine.TryFire(1f), Is.True);
            Assert.That(machine.TryFire(1f), Is.False);
        }

        [Test]
        public void ReloadRestoresMagazine()
        {
            FireModeStateMachine machine = new FireModeStateMachine(FireMode.FullAuto, 600f, 1, 10);
            machine.StartReload();
            Assert.That(machine.IsReloading, Is.True);
            machine.FinishReload();
            Assert.That(machine.MagazineRoundCount, Is.EqualTo(10));
        }

        [Test]
        public void JamCanBeClearedByRackingSlide()
        {
            FireModeStateMachine machine = new FireModeStateMachine(FireMode.Semi, 600f, 1, 10);
            machine.SimulateJam();
            Assert.That(machine.IsJammed, Is.True);
            machine.RackSlide();
            Assert.That(machine.IsJammed, Is.False);
        }
    }
}
