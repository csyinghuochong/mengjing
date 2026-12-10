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

            // 雾：场景只用了 Linear(FOG_LINEAR) 和 ExponentialSquared(FOG_EXP2)，没有 Exponential
            "FOG_EXP",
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
