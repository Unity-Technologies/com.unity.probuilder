using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;

// UUM-160125: once a PolyShape has points, the tool must keep drawing on the plane the first point was placed on
// (for example the top face of another mesh), not fall back to the scene view grid plane.
public class PolyShapeToolPlaneTests
{
    GameObject m_GameObject;
    PolyShapeTool m_Tool;

    [SetUp]
    public void SetUp()
    {
        m_GameObject = new GameObject("PolyShape");
        m_Tool = ScriptableObject.CreateInstance<PolyShapeTool>();
    }

    [TearDown]
    public void TearDown()
    {
        m_Tool.polygon = null;
        Object.DestroyImmediate(m_Tool);
        Object.DestroyImmediate(m_GameObject);
    }

    static IEnumerable<TestCaseData> PlaneCases()
    {
        var points = new[]
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(2f, 0f, 0f),
            new Vector3(2f, 0f, 2f),
            new Vector3(0f, 0f, 2f),
        };

        // Drawn on top of a 1 unit high mesh: the plane is above the y = 0 grid.
        foreach (int count in new[] { 1, 2, 3, 4 })
            yield return new TestCaseData(new Vector3(-1f, 1f, -1f), Quaternion.identity, points, count)
                .SetName($"Plane_OnTopOfMesh_{count}Points_StaysOnFirstPointPlane");

        // Drawn on a side face: the plane is not parallel to the grid.
        yield return new TestCaseData(new Vector3(3f, 0.5f, -2f), Quaternion.Euler(0f, 0f, 90f), points, 1)
            .SetName("Plane_OnSideFace_1Point_StaysOnFirstPointPlane");

        yield return new TestCaseData(new Vector3(3f, 0.5f, -2f), Quaternion.Euler(0f, 0f, 90f), points, 4)
            .SetName("Plane_OnSideFace_4Points_StaysOnFirstPointPlane");
    }

    [TestCaseSource(nameof(PlaneCases))]
    public void Plane_WithPoints_PassesThroughPointsAlongPolygonUp(Vector3 position, Quaternion rotation, Vector3[] points, int count)
    {
        m_GameObject.transform.SetPositionAndRotation(position, rotation);
        var polyShape = m_GameObject.AddComponent<PolyShape>();
        for (int i = 0; i < count; i++)
            polyShape.m_Points.Add(points[i]);

        m_Tool.polygon = polyShape;

        var plane = m_Tool.plane;
        var up = m_GameObject.transform.up;

        Assert.That(Mathf.Abs(Vector3.Dot(plane.normal, up)), Is.EqualTo(1f).Within(1e-5f));
        for (int i = 0; i < count; i++)
        {
            var worldPoint = m_GameObject.transform.TransformPoint(points[i]);
            Assert.That(plane.GetDistanceToPoint(worldPoint), Is.EqualTo(0f).Within(1e-4f), $"point {i}");
        }
    }
}
