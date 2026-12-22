using UnityEngine.Rendering;
using UObject = UnityEngine.Object;

namespace UnityEngine.ProBuilder
{
    static partial class SelectionPickerRenderer
    {
        internal static class SelectionPickerRendererCommandBuffer
        {
            static readonly int k_ScreenParams = Shader.PropertyToID("_ScreenParams");
            static readonly int k_OrthoParams = Shader.PropertyToID("unity_OrthoParams");

            public static Texture2D RenderLookupTexture(
                Camera camera,
                GameObject[] depthObjects,
                GameObject[] pickerObjects,
                int width = -1,
                int height = -1)
            {
                bool autoSize = width < 0 || height < 0;

                int _width = autoSize ? (int)camera.pixelRect.width : width;
                int _height = autoSize ? (int)camera.pixelRect.height : height;

                RenderTextureDescriptor descriptor = new RenderTextureDescriptor()
                {
                    width = _width,
                    height = _height,
                    colorFormat = renderTextureFormat,
                    autoGenerateMips = false,
                    depthBufferBits = 16,
                    dimension = UnityEngine.Rendering.TextureDimension.Tex2D,
                    enableRandomWrite = false,
                    memoryless = RenderTextureMemoryless.None,
                    sRGB = false,
                    useMipMap = false,
                    volumeDepth = 1,
                    msaaSamples = 1
                };

                RenderTexture rt = RenderTexture.GetTemporary(descriptor);

                GameObject go = new GameObject();
                Camera renderCam = go.AddComponent<Camera>();
                renderCam.CopyFrom(camera);
                renderCam.enabled = false;
                renderCam.targetTexture = rt;

                CommandBuffer cmd = new CommandBuffer { name = "ProBuilder Selection Picker" };
                cmd.SetRenderTarget(rt);
                cmd.ClearRenderTarget(true, true, Color.white);
                cmd.SetViewProjectionMatrices(renderCam.worldToCameraMatrix, renderCam.projectionMatrix);
                cmd.SetGlobalVector(k_ScreenParams, new Vector4(_width, _height, 1f + 1f / _width, 1f + 1f / _height));
                cmd.SetGlobalVector(k_OrthoParams, new Vector4(renderCam.orthographicSize * renderCam.aspect, renderCam.orthographicSize, 0f, renderCam.orthographic ? 1f : 0f));

                if (depthObjects != null)
                {
                    foreach (GameObject depthObject in depthObjects)
                        DrawPickingObject(cmd, depthObject);
                }

                foreach (GameObject pickerObject in pickerObjects)
                    DrawPickingObject(cmd, pickerObject);

                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Release();

                RenderTexture prev = RenderTexture.active;
                RenderTexture.active = rt;

                Texture2D img = new Texture2D(_width, _height, textureFormat, false, false);
                img.ReadPixels(new Rect(0, 0, _width, _height), 0, 0);
                img.Apply();

                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);

                UObject.DestroyImmediate(go);

                return img;
            }

            static void DrawPickingObject(CommandBuffer cmd, GameObject pickingObject)
            {
                MeshRenderer renderer = pickingObject.GetComponent<MeshRenderer>();
                Mesh mesh = pickingObject.GetComponent<MeshFilter>().sharedMesh;
                Material material = renderer.sharedMaterial;

                // Depth mask objects reuse the ProBuilderMesh mesh, which has one submesh per material.
                for (int submesh = 0, count = mesh.subMeshCount; submesh < count; submesh++)
                    cmd.DrawRenderer(renderer, material, submesh, 0);
            }
        }
    }
}
