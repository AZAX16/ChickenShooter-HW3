using NUnit.Framework;
using UnityEngine;

namespace ChickenShooter.Tests
{
    public sealed class MouseViewportTests
    {
        [Test]
        public void PointerAtEdgeKeepsTheWholeHitboxVisible()
        {
            Vector2 result = PlayerShip.ClampToViewport(new Vector2(-20, 20),
                Rect.MinMaxRect(-8, -5, 8, 5), new Vector2(.25f, .5f));
            Assert.That(result, Is.EqualTo(new Vector2(-7.75f, 4.5f)));
        }

        [Test]
        public void NarrowViewportNeverInvertsClampLimits()
        {
            Vector2 result = PlayerShip.ClampToViewport(new Vector2(12, -12),
                Rect.MinMaxRect(-.1f, -.1f, .1f, .1f), Vector2.one);
            Assert.That(result, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void TargetInsideTheArenaIsUnchanged()
        {
            var target = new Vector2(1.4f, -2.8f);
            Assert.That(PlayerShip.ClampToViewport(target,
                Rect.MinMaxRect(-8, -5, 8, 5), Vector2.one * .3f), Is.EqualTo(target));
        }
    }
}
