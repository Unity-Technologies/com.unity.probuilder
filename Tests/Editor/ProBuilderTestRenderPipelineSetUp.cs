#if UNITY_7000_0_OR_NEWER
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

class ProBuilderTestRenderPipelineAsset : RenderPipelineAsset<ProBuilderTestRenderPipeline>
{
    protected override RenderPipeline CreatePipeline() => new ProBuilderTestRenderPipeline();
}

class ProBuilderTestRenderPipeline : RenderPipeline
{
    readonly CommandBuffer m_Cmd = new CommandBuffer { name = "ProBuilder Test Render Pipeline Clear" };

    protected override void Render(ScriptableRenderContext context, List<Camera> cameras)
    {
        foreach (var camera in cameras)
        {
            context.SetupCameraProperties(camera);
            m_Cmd.ClearRenderTarget(true, true, camera.backgroundColor);
            context.ExecuteCommandBuffer(m_Cmd);
            m_Cmd.Clear();
            context.Submit();
        }
    }

    protected override void Dispose(bool disposing)
    {
        m_Cmd.Release();
        base.Dispose(disposing);
    }
}

[SetUpFixture]
public class ProBuilderTestRenderPipelineSetUp
{
    ProBuilderTestRenderPipelineAsset m_Asset;

    [OneTimeSetUp]
    public void AssignRenderPipelineWhenNoneIsActive()
    {
        if (GraphicsSettings.currentRenderPipeline != null)
            return;

        m_Asset = ScriptableObject.CreateInstance<ProBuilderTestRenderPipelineAsset>();
        m_Asset.hideFlags = HideFlags.HideAndDontSave;
        GraphicsSettings.defaultRenderPipeline = m_Asset;
    }

    [OneTimeTearDown]
    public void RestoreNoRenderPipeline()
    {
        if (m_Asset == null)
            return;

        GraphicsSettings.defaultRenderPipeline = null;
        Object.DestroyImmediate(m_Asset);
    }
}
#endif
