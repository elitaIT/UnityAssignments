using NUnit.Framework;
using UnityEngine;

namespace UnityAssignments.Plane.Tests
{
    public sealed class AeroMathTests
    {
        private const float Slope = 5.2f;
        private const float Stall = 15f * Mathf.Deg2Rad;

        [Test] public void HorizontalFlowHasZeroAngle()
            => Assert.That(AeroMath.AngleOfAttack(new Vector3(3f, 0f, 40f)), Is.EqualTo(0f).Within(1e-6f));

        [Test] public void FlowFromBelowGivesPositiveAngle()
            => Assert.That(AeroMath.AngleOfAttack(new Vector3(0f, -10f, 10f)), Is.EqualTo(Mathf.PI * .25f).Within(1e-6f));

        [Test] public void LiftIsLinearBeforeStall()
        {
            const float alpha = 8f * Mathf.Deg2Rad;
            float lift = AeroMath.LiftCoefficient(alpha, Slope, Stall, out float depth);
            Assert.That(lift, Is.EqualTo(Slope * alpha).Within(1e-6f));
            Assert.That(depth, Is.Zero);
        }

        [Test] public void LiftDecaysAtAndBeyondFullStall()
        {
            float peak = AeroMath.LiftCoefficient(Stall, Slope, Stall, out _);
            float full = AeroMath.LiftCoefficient(Stall + 10f * Mathf.Deg2Rad, Slope, Stall, out float depth);
            float fade = AeroMath.LiftCoefficient(Stall + 40f * Mathf.Deg2Rad, Slope, Stall, out _);
            float end = AeroMath.LiftCoefficient(Stall + 70f * Mathf.Deg2Rad, Slope, Stall, out _);
            Assert.That(depth, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(full, Is.EqualTo(.4f * peak).Within(1e-6f));
            Assert.That(fade, Is.EqualTo(.2f * peak).Within(1e-6f));
            Assert.That(end, Is.EqualTo(0f).Within(1e-6f));
        }

        [Test] public void LiftIsOddOnBothSidesOfStall()
        {
            foreach (float a in new[] {5f, 20f, 50f})
            {
                float positive = AeroMath.LiftCoefficient(a * Mathf.Deg2Rad, Slope, Stall, out float p);
                float negative = AeroMath.LiftCoefficient(-a * Mathf.Deg2Rad, Slope, Stall, out float n);
                Assert.That(negative, Is.EqualTo(-positive).Within(1e-6f));
                Assert.That(n, Is.EqualTo(p).Within(1e-6f));
            }
        }

        [Test] public void DragRisesWithStallDepth()
        {
            float a = Stall + 10f * Mathf.Deg2Rad;
            float lift = AeroMath.LiftCoefficient(a, Slope, Stall, out float depth);
            float attached = AeroMath.DragCoefficient(.02f, .07f, lift, a, 0f);
            float stalled = AeroMath.DragCoefficient(.02f, .07f, lift, a, depth);
            Assert.That(stalled, Is.GreaterThan(attached));
            Assert.That(stalled - attached, Is.EqualTo(1.2f * Mathf.Pow(Mathf.Sin(a), 2f)).Within(1e-6f));
        }

        [Test] public void DynamicPressureUsesSeaLevelDensityAndSpeedSquared()
        {
            Assert.That(AeroMath.DynamicPressure(20f), Is.EqualTo(245f).Within(1e-4f));
            Assert.That(AeroMath.DynamicPressure(40f), Is.EqualTo(4f * AeroMath.DynamicPressure(20f)).Within(1e-4f));
        }
    }
}
