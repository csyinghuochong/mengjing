using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace ET.Client
{
    internal static class MapRenderTextureExporter
    {
        [MenuItem("Tools/地图/导出当前地图 PNG")]
        private static void ExportCurrentMap()
        {
            Camera mapCamera = EditorApplication.isPlaying ? GameObject.Find("MapCamera")?.GetComponent<Camera>() : null;
            RenderTexture source = mapCamera != null ? mapCamera.targetTexture : null;
            if (source == null || !source.IsCreated())
            {
                EditorUtility.DisplayDialog("导出地图 PNG", "请进入 Play 模式，并打开目标场景的大地图。", "确定");
                return;
            }

            string path = EditorUtility.SaveFilePanel("导出地图 PNG", string.Empty, source.name, "png");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            WritePng(source, path);
            Debug.Log($"已导出地图 PNG（{source.width} × {source.height}）\n{path}");
        }

        private static void WritePng(RenderTexture source, string path)
        {
            RenderTexture previousTarget = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            RenderTexture exportTarget = RenderTexture.GetTemporary(source.width, source.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Texture2D image = null;

            try
            {
                // Sample the resolved map and write display colors to a single-sample target.
                GL.sRGBWrite = exportTarget.sRGB;
                Graphics.Blit(source, exportTarget);

                RenderTexture.active = exportTarget;
                image = new Texture2D(exportTarget.width, exportTarget.height, exportTarget.graphicsFormat, TextureCreationFlags.None);
                image.ReadPixels(new Rect(0, 0, image.width, image.height), 0, 0, false);
                image.Apply(false);
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previousTarget;
                GL.sRGBWrite = previousSrgbWrite;
                RenderTexture.ReleaseTemporary(exportTarget);
                if (image != null)
                {
                    UnityEngine.Object.DestroyImmediate(image);
                }
            }
        }
    }
}
