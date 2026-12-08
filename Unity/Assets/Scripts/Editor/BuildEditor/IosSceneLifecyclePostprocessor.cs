#if UNITY_IOS
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace ET
{
    internal static class IosSceneLifecyclePostprocessor
    {
        private const string SceneManifest = "UIApplicationSceneManifest";
        private const string SceneConfigurations = "UISceneConfigurations";
        private const string ApplicationRole = "UIWindowSceneSessionRoleApplication";
        private const string DelegateClassName = "UISceneDelegateClassName";
        private const string SceneDelegate = "MengjingSceneDelegate";
        private const string SceneSource = "Classes/MengjingSceneDelegate.mm";

        [PostProcessBuild(10001)]
        public static void OnPostprocessBuild(BuildTarget target, string buildPath)
        {
            if (target != BuildTarget.iOS)
                return;

            string template = Path.Combine(Application.dataPath,
                "Scripts/Editor/BuildEditor/MengjingSceneDelegate.mm.txt");
            Apply(buildPath, template);
        }

        internal static void Apply(string buildPath, string template)
        {
            string plistPath = Path.Combine(buildPath, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);

            if (plist.root[SceneManifest] is PlistElementDict existingManifest)
            {
                // A Unity version or another plugin may already provide its own scene delegate.
                var configurations = existingManifest[SceneConfigurations] as PlistElementDict;
                var applicationScenes = configurations?[ApplicationRole] as PlistElementArray;
                if (applicationScenes == null || !applicationScenes.values.Any(scene =>
                        (scene as PlistElementDict)?[DelegateClassName]?.AsString() == SceneDelegate))
                    return;
            }
            else
            {
                PlistElementDict manifest = plist.root.CreateDict(SceneManifest);
                manifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
                PlistElementDict scene = manifest.CreateDict(SceneConfigurations).CreateArray(ApplicationRole).AddDict();
                scene.SetString("UISceneConfigurationName", "Game");
                scene.SetString(DelegateClassName, SceneDelegate);
            }

            string projectPath = PBXProject.GetPBXProjectPath(buildPath);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            string fileGuid = project.FindFileGuidByProjectPath(SceneSource);
            if (string.IsNullOrEmpty(fileGuid))
                fileGuid = project.AddFile(SceneSource, SceneSource, PBXSourceTree.Source);

            project.AddFileToBuild(project.GetUnityFrameworkTargetGuid(), fileGuid);
            File.Copy(template, Path.Combine(buildPath, SceneSource), true);
            project.WriteToFile(projectPath);
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
