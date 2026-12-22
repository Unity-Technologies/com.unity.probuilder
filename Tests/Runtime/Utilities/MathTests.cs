using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Math = UnityEngine.ProBuilder.Math;

class MathTests
{
    static IEnumerable<TestCaseData> s_ReflectPointCases()
    {
        yield return new TestCaseData(new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f));
        yield return new TestCaseData(new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(0f, -1f));
        yield return new TestCaseData(new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(1f, -1f));
        yield return new TestCaseData(new Vector2(3f, 4f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(-3f, 4f));
        yield return new TestCaseData(new Vector2(-3f, 4f), new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(3f, 4f));
        yield return new TestCaseData(new Vector2(2f, 0f), new Vector2(1f, 1f), new Vector2(4f, 4f), new Vector2(0f, 2f));
    }

    // UUM-157579
    [TestCaseSource(nameof(s_ReflectPointCases))]
    public void ReflectPoint_ReturnsMirrorImageAcrossLine(Vector2 point, Vector2 lineStart, Vector2 lineEnd, Vector2 expected)
    {
        var reflected = Math.ReflectPoint(point, lineStart, lineEnd);

        Assert.That(reflected.x, Is.EqualTo(expected.x).Within(0.0001f));
        Assert.That(reflected.y, Is.EqualTo(expected.y).Within(0.0001f));
    }

    static IEnumerable<TestCaseData> s_AverageVector4Cases()
    {
        var values = new[]
        {
            new Vector4(1f, 2f, 3f, 4f),
            new Vector4(3f, 6f, 9f, 12f),
            new Vector4(-1f, 0f, 1f, -2f),
        };

        yield return new TestCaseData(values, null, new Vector4(1f, 8f / 3f, 13f / 3f, 14f / 3f)).SetName("AverageVector4_AllValues");
        yield return new TestCaseData(values, new[] { 0, 1 }, new Vector4(2f, 4f, 6f, 8f)).SetName("AverageVector4_WithIndexes");
        yield return new TestCaseData(new[] { new Vector4(0f, 0f, 0f, 1f) }, null, new Vector4(0f, 0f, 0f, 1f)).SetName("AverageVector4_OnlyW");
    }

    // UUM-162783
    [TestCaseSource(nameof(s_AverageVector4Cases))]
    public void Average_Vector4_AveragesAllFourComponents(Vector4[] values, int[] indexes, Vector4 expected)
    {
        var average = Math.Average(values, indexes);

        for (int i = 0; i < 4; i++)
            Assert.That(average[i], Is.EqualTo(expected[i]).Within(0.0001f), $"component {i}");
    }
}
