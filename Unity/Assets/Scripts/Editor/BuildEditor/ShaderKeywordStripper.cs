using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace ET
{
    /// <summary>
    /// 打包（含AB包）编译Shader时，剔除项目中用不到的关键字变体，减少包体和运行时Shader内存。
    /// 规则：变体只要包含 StripKeywords 中任意一个关键字就剔除。
    /// 新增规则前先确认没有场景/材质/代码用到对应功能，否则真机上会出现效果丢失或紫色。
    /// </summary>
    public class ShaderKeywordStripper : IPreprocessShaders
    {
        private const string EnabledKey = "ShaderKeywordStripper.Enabled";
        private const string MenuPath = "Tools/Shader变体剔除/启用剔除";

        private static readonly HashSet<string> StripKeywords = new()
        {
            // 光照贴图：Assets/Bundles/Scenes 下所有场景都没有使用烘焙光照贴图
            "LIGHTMAP_ON",
            "DIRLIGHTMAP_COMBINED",
            "DYNAMICLIGHTMAP_ON",
            "LIGHTMAP_SHADOW_MIXING",
            "SHADOWS_SHADOWMASK",

            "_MIXED_LIGHTING_SUBTRACTIVE",

            // 雾：场景只用了 Linear(FOG_LINEAR) 和 ExponentialSquared(FOG_EXP2)，没有 Exponential
            "FOG_EXP",

            // 没有 Entities 包，不会用到 DOTS 实例化
            "DOTS_INSTANCING_ON",

            // 场景灯光都没有设置 Cookie
            "_LIGHT_COOKIES",

            // 只保留了 Simple 一个画质档：主光 1 级级联、无屏幕空间阴影、无软阴影
            "_MAIN_LIGHT_SHADOWS_CASCADE",
            "_MAIN_LIGHT_SHADOWS_SCREEN",
            "_SHADOWS_SOFT",
            "_SHADOWS_SOFT_LOW",
            "_SHADOWS_SOFT_MEDIUM",
            "_SHADOWS_SOFT_HIGH",

            // Simple 档未开启的 URP 功能（URP 自己的剔除一般已处理，这里兜底）
            "_REFLECTION_PROBE_BLENDING",
            "_REFLECTION_PROBE_BOX_PROJECTION",
            "_SCREEN_SPACE_OCCLUSION",
            "_DBUFFER_MRT1",
            "_DBUFFER_MRT2",
            "_DBUFFER_MRT3",
            "_LIGHT_LAYERS",
            "_WRITE_RENDERING_LAYERS",
            "_FORWARD_PLUS",

            // 延迟渲染专用，项目使用前向渲染
            "_RENDER_PASS_ENABLED",
            "_GBUFFER_NORMALS_OCT",

            // 调试视图
            "DEBUG_DISPLAY",
        };

        public int callbackOrder => 100;

        private static bool Enabled => EditorPrefs.GetBool(EnabledKey, true);

        [MenuItem(MenuPath)]
        private static void ToggleEnabled()
        {
            EditorPrefs.SetBool(EnabledKey, !Enabled);
            Debug.Log($"Shader变体剔除: {(Enabled ? "已启用" : "已禁用")}");
        }

        [MenuItem(MenuPath, true)]
        private static bool ToggleEnabledValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (!Enabled || data.Count == 0)
            {
                return;
            }

            int before = data.Count;

            // Meta Pass 只在编辑器烘焙光照时使用，运行时不需要
            if (snippet.passType == PassType.Meta)
            {
                data.Clear();
                Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null,
                    "[ShaderKeywordStripper] {0} | Meta Pass | 剔除 {1}", shader.name, before);
                return;
            }

            for (int i = data.Count - 1; i >= 0; --i)
            {
                if (ShouldStrip(data[i]))
                {
                    data.RemoveAt(i);
                }
            }

            int stripped = before - data.Count;
            if (stripped > 0)
            {
                Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null,
                    "[ShaderKeywordStripper] {0} | {1} {2} | {3} -> {4} (剔除 {5})",
                    shader.name, snippet.passName, snippet.shaderType, before, data.Count, stripped);
            }
        }

        private static bool ShouldStrip(ShaderCompilerData compilerData)
        {
            foreach (ShaderKeyword keyword in compilerData.shaderKeywordSet.GetShaderKeywords())
            {
                if (StripKeywords.Contains(keyword.name))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
