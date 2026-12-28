using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;
using System.IO;
using UnityEditor.SceneManagement;
public static class RoyalFlow16Setup {
 const string D="Assets/AIModel/RoyalNPC_V16/";
 const string S=@"C:\Users\Administrator.DESKTOP-0DOPE9C\Downloads\MageMotion16\";
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Build;}
 static void Build(){
 if(Directory.Exists(D)||EditorApplication.isPlayingOrWillChangePlaymode)return;
 var files=new[]{"NPC_Idle_01.fbx","Walk.fbx","NPC_Talk_01.fbx","Flow_BaseColor.png"};
 foreach(var f in files)if(!File.Exists(S+f)){Debug.LogError("Royal16 missing "+f);return;}
 AssetDatabase.CreateFolder("Assets/AIModel","RoyalNPC_V16");
 foreach(var f in files.Reverse()){File.Copy(S+f,D+f);AssetDatabase.ImportAsset(D+f,ImportAssetOptions.ForceSynchronousImport);}
 var tex=(TextureImporter)AssetImporter.GetAtPath(D+files[3]);tex.maxTextureSize=4096;tex.sRGBTexture=true;tex.SaveAndReimport();
 var mat=new Material(Shader.Find(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null?"Unlit/Texture":"Universal Render Pipeline/Unlit"));mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(D+files[3]);AssetDatabase.CreateAsset(mat,D+"RoyalFlow.mat");
 var ctrl=AnimatorController.CreateAnimatorControllerAtPath(D+"RoyalFlow.controller");var sm=ctrl.layers[0].stateMachine;ctrl.AddParameter("Action",AnimatorControllerParameterType.Int);
 var names=new[]{"Idle","Walk","Talk"};var report="Royal16 ";
 for(int i=0;i<3;i++){
 var p=D+files[i];var imp=(ModelImporter)AssetImporter.GetAtPath(p);imp.animationType=ModelImporterAnimationType.Generic;imp.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;imp.animationCompression=ModelImporterAnimationCompression.Off;imp.importAnimation=true;
 foreach(var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>())imp.AddRemap(new AssetImporter.SourceAssetIdentifier(m),mat);
 var clips=imp.defaultClipAnimations;foreach(var c in clips){c.name=names[i];c.loopTime=true;}imp.clipAnimations=clips;imp.SaveAndReimport();
 var clip=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
 var state=sm.AddState(names[i],new Vector3(330,50+90*i,0));state.motion=clip;if(i==0)sm.defaultState=state;
 var tr=sm.AddAnyStateTransition(state);tr.hasExitTime=false;tr.hasFixedDuration=true;tr.duration=.18f;tr.canTransitionToSelf=false;tr.AddCondition(AnimatorConditionMode.Equals,i,"Action");report+=names[i]+"="+clip.length+"s ";}
 var scene=EditorSceneManager.NewPreviewScene();try{
 var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(D+files[0]),scene);PrefabUtility.UnpackPrefabInstance(obj,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);obj.name="RoyalFlow";
 var a=obj.GetComponent<Animator>()??obj.AddComponent<Animator>();a.runtimeAnimatorController=ctrl;a.applyRootMotion=false;
 foreach(var r in obj.GetComponentsInChildren<SkinnedMeshRenderer>()){r.sharedMaterials=r.sharedMaterials.Select(x=>mat).ToArray();report+="bones="+r.bones.Length+" ";}
 var prefab=PrefabUtility.SaveAsPrefabAsset(obj,D+"RoyalFlow.prefab");AssetDatabase.SaveAssets();
 foreach(var st in sm.states){var c=(AnimationClip)st.state.motion;var binds=AnimationUtility.GetCurveBindings(c);report+=" bindings="+binds.Length+" missing="+binds.Count(b=>b.path!=""&&obj.transform.Find(b.path)==null);c.SampleAnimation(obj,c.length*.35f);}
 Selection.activeObject=prefab;EditorGUIUtility.PingObject(prefab);Debug.Log(report+" texture="+mat.mainTexture.width+" states="+sm.states.Length,prefab);
 }finally{EditorSceneManager.ClosePreviewScene(scene);}
 }
}