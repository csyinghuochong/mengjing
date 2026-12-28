using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static class QuestScoutSetup1227 {
 const string N="任务NPC-探险者", F="Assets/AIModel/"+N+"/", Base=F+N;
 static readonly string[] names={"Idle","Walk","Run","Talk"};
 [InitializeOnLoadMethod] static void Init(){EditorApplication.delayCall+=Build;}
 static void Build(){
 if(EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(Base+".prefab") || !File.Exists(Base+".fbx"))return;
 if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Build;return;}
 string report="Library/QuestScout1227.txt";
 try{
 var clips=new List<AnimationClip>();
 foreach(var n in names){
 string path=Base+(n=="Idle"?"":"@"+n)+".fbx";
 var imp=(ModelImporter)AssetImporter.GetAtPath(path);
 imp.animationType=ModelImporterAnimationType.Generic;
 imp.importAnimation=true;
 imp.materialImportMode=ModelImporterMaterialImportMode.None;
 imp.animationCompression=ModelImporterAnimationCompression.Off;
 var arr=imp.defaultClipAnimations;
 if(arr.Length!=1)throw new System.Exception(path+" clip count "+arr.Length);
 arr[0].name=n;arr[0].loopTime=n!="Talk";imp.clipAnimations=arr;imp.SaveAndReimport();
 var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(x=>x.name==n);
 clips.Add(clip);
 }
 var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"_BaseColor.jpg");
 var shader=Shader.Find("Universal Render Pipeline/Lit");
 if(!tex||!shader)throw new System.Exception("missing texture or URP shader");
 var mat=AssetDatabase.LoadAssetAtPath<Material>(Base+".mat");
 if(!mat){mat=new Material(shader);AssetDatabase.CreateAsset(mat,Base+".mat");}
 mat.SetTexture("_BaseMap",tex);mat.SetFloat("_Smoothness",.14f);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
 var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(Base+".controller");
 if(!ctrl){
 ctrl=AnimatorController.CreateAnimatorControllerAtPath(Base+".controller");
 var sm=ctrl.layers[0].stateMachine;
 ctrl.AddParameter("Speed",AnimatorControllerParameterType.Float);
 ctrl.AddParameter("Talk",AnimatorControllerParameterType.Trigger);
 var states=clips.Select((c,i)=>{var st=sm.AddState(c.name,new Vector3(310,50+85*i,0));st.motion=c;return st;}).ToArray();
 sm.defaultState=states[0];
 System.Action<int,int,bool,float> link=(a,b,greater,value)=>{var tr=states[a].AddTransition(states[b]);tr.hasExitTime=false;tr.duration=.12f;tr.AddCondition(greater?AnimatorConditionMode.Greater:AnimatorConditionMode.Less,value,"Speed");};
 link(0,2,true,.65f);link(0,1,true,.05f);link(1,0,false,.05f);link(1,2,true,.65f);link(2,0,false,.05f);link(2,1,false,.65f);
 var talk=sm.AddAnyStateTransition(states[3]);talk.canTransitionToSelf=false;talk.duration=.13f;talk.AddCondition(AnimatorConditionMode.If,0,"Talk");
 var done=states[3].AddTransition(states[0]);done.hasExitTime=true;done.exitTime=.98f;done.duration=.12f;
 }
 AssetDatabase.SaveAssets();
 var scene=EditorSceneManager.NewPreviewScene();
 try{
 var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Base+".fbx"),scene);
 PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
 go.name=N;
 var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();skin.sharedMaterial=mat;
 var anim=go.GetComponent<Animator>()??go.AddComponent<Animator>();
 var bones=go.GetComponentsInChildren<Transform>();
 System.Func<string,Transform> bone=n=>bones.First(x=>x.name==n);
 Vector3 front=bone("Left_Toes").position+bone("Right_Toes").position-bone("Left_Foot").position-bone("Right_Foot").position;
 front.y=0;go.transform.rotation=Quaternion.FromToRotation(front.normalized,Vector3.forward)*go.transform.rotation;
 var lines=new List<string>();
 foreach(var clip in clips){
 var binds=AnimationUtility.GetCurveBindings(clip);
 var missing=binds.Where(b=>b.path!=""&&!go.transform.Find(b.path)).ToArray();
 if(missing.Length!=0||binds.Length==0)throw new System.Exception(clip.name+" missing bindings "+missing.Length);
 lines.Add(clip.name+" "+clip.length+"s curves="+binds.Length+" loop="+clip.isLooping);
 }
 anim.runtimeAnimatorController=ctrl;anim.applyRootMotion=false;
 var saved=PrefabUtility.SaveAsPrefabAsset(go,Base+".prefab");
 if(!saved||!saved.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.GetTexture("_BaseMap")||saved.GetComponent<Animator>().runtimeAnimatorController.animationClips.Length!=4)throw new System.Exception("prefab check");
 lines.Add("OK "+skin.sharedMesh.vertexCount+" vertices "+skin.bones.Length+" bones "+tex.width+" texture");
 File.WriteAllLines(report,lines);Debug.Log("QuestScout1227 "+string.Join(" | ",lines));EditorGUIUtility.PingObject(saved);
 }finally{EditorSceneManager.ClosePreviewScene(scene);}
 }catch(System.Exception ex){File.WriteAllText(report,ex.ToString());Debug.LogException(ex);}
 }
}
