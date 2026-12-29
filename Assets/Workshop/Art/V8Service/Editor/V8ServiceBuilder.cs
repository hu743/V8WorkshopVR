// B2 | Unity 2022.3, Built-in. Editor only. BMW M4 G82 by hang0611-code, CC BY 4.0. See G82Kit/Credits.txt.
// Coordinates are metres; the viewer at (0,1.6,0) looks toward +Z.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace WorkshopB
{
    public static class V8ServiceBuilder
    {
        const string Art = "Assets/Workshop/Art";
        const string Data = Art + "/G82_V8";
        const string Source = Art + "/G82_Workbay/PF_Workbay.prefab";
        const string MotorPrefab = Art + "/V8Service/PF_V8_Service.prefab";
        const string Tests = "Assets/Workshop/Tests/B";
        const string SceneFile = Tests + "/B_Workbay_V8.unity";
        const string PrefabFile = Data + "/PF_Workbay.prefab";
        const string RootName = "PF_Workbay";
        const string Menu = "Workshop B/V8/";
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);

        [MenuItem(Menu + "1  生成精细版车间")]
        public static void Generate()
        {
            try {
                string problem = Blocker();
                if (problem != null) { Notice(problem); return; }
                if (!EditorUtility.DisplayDialog("V8 精细工位",
                    "将切换到全新的 B_Workbay_V8 测试场景，按已保存的 G82 工位预制体生成副本，装入可拆线束的 V8。\n\n当前场景不会被写入。已有同名作品时会停止。",
                    "生成并打开","取消")) return;
                Create();
                Notice("已创建 B_Workbay_V8 和 PF_Workbay。\n选择「游戏」查看全景，使用 Workshop B → V8 菜单预览动作。\n交接前请复位。");
            } catch (Exception e) { Debug.LogException(e); Notice("生成停止。请查看控制台。\n" + e.Message); }
        }

        static void Notice(string message) => EditorUtility.DisplayDialog("Workshop B",message,"知道了");
        static string EditorIssue()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || EditorApplication.isPaused)
                return "请先退出播放模式，等待导入和编译结束。";
            if (PrefabStageUtility.GetCurrentPrefabStage()!=null || SceneManager.sceneCount!=1)
                return "请退出预制体编辑模式，只打开一个普通场景。";
            return null;
        }
        static bool Exists(string path) => File.Exists(path) || Directory.Exists(path)
            || File.Exists(path+".meta") || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path));
        internal static string Blocker()
        {
            var err = EditorIssue();
            if (err!=null) return err;
            var bay=AssetDatabase.LoadAssetAtPath<GameObject>(Source);
            var motor=AssetDatabase.LoadAssetAtPath<GameObject>(MotorPrefab);
            if(!bay) return "未找到已生成的宝马工位。请先使用 Workshop B → G82 → 1 生成 BMW 车间。";
            if(!motor || !motor.transform.Find("Part_Harness/WIREA") || !motor.transform.Find("Part_Harness/WIREB") ||
               motor.GetComponentsInChildren<MeshFilter>().Length!=16) return "发动机包不完整，请检查 V8Service 目录。";
            foreach(var asset in new[]{motor,bay}){
                if(asset.GetComponentsInChildren<MeshFilter>(true).Any(f=>!f.sharedMesh) ||
                   asset.GetComponentsInChildren<Renderer>(true).Any(r=>r.sharedMaterials.Any(m=>!m || !m.shader)))
                    return "缺少网格或材质，请先恢复工位和 V8 包的资源。";
            }
            foreach(string path in new[]{"CarBody","HoodPivot","Bench/Tray_01","EngineRoot/Base",
                    "EngineRoot/Part_Harness/Harness_Placeholder","Poses/End_Hood","Poses/Lift_Engine",
                    "Poses/Above_Bench","Poses/End_Engine","Poses/Lift_Harness","Poses/End_Harness"})
                if(!bay.transform.Find(path)) return "已保存的 G82 工位与初版结构不符，缺少 "+path+"。原文件未变动。";
            if(bay.transform.Find("EngineRoot").childCount!=3)
                return "原工位的发动机层级已有改动，工具已停止。";
            if (Exists(SceneFile) || Exists(PrefabFile) || Exists(Data))
                return "已有同名场景、预制体或资源目录，已停止，未覆盖。\n如已生成，请使用 Workshop B → V8 → 打开已有 B 场景。";
            if (SceneManager.GetActiveScene().isDirty)
                return "当前场景有未保存改动。请先自行处理改动，再生成。不要把临时编辑保存到公共场景。";
            if (GraphicsSettings.currentRenderPipeline!=null || Shader.Find("Standard")==null)
                return "此工具用于 Built-in 渲染管线，不会改工程渲染设置。";
            return null;
        }
        [MenuItem(Menu + "打开已有 B 场景")]
        public static void OpenExisting()
        {
            string err=EditorIssue();
            if (err!=null) { Notice(err); return; }
            if (!File.Exists(SceneFile)) { Notice("请先生成精细版车间。"); return; }
            var s=SceneManager.GetActiveScene();
            if(s.path==SceneFile) return;
            if(s.isDirty) { Notice("请先处理当前场景尚未保存的改动。"); return; }
            EditorSceneManager.OpenScene(SceneFile);
        }
        static void Folder(string p)
        {
            if(AssetDatabase.IsValidFolder(p)) return;
            int k=p.LastIndexOf('/');
            if(k<0 || Exists(p)) throw new IOException("无法新建目录 " + p);
            string parent=p.Substring(0,k);
            Folder(parent);
            if(AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(parent,p.Substring(k+1)))!=p)
                throw new IOException("无法新建目录 " + p);
        }
        internal static void Create()
        {
            string issue=Blocker();
            if(issue!=null) throw new InvalidOperationException(issue);
            Folder(Tests); Folder(Data);
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(!scene.IsValid() || scene!=SceneManager.GetActiveScene() || scene.path!="")
                throw new InvalidOperationException("无法建立独立测试场景。");
            // Operate solely on an unlinked copy. No edits to the original scene or prefab.
            var clone=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
            clone.name=RootName;
            var r=clone.transform;
            var old=r.Find("EngineRoot"); int index=old.GetSiblingIndex();
            if(PrefabUtility.IsPartOfPrefabInstance(clone))
                PrefabUtility.UnpackPrefabInstance(clone,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            Object.DestroyImmediate(old.gameObject);
            var motor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MotorPrefab),r);
            motor.name="EngineRoot";
            motor.transform.SetSiblingIndex(index);
            motor.transform.localPosition=V(-.78f,.211f,1.59f);
            motor.transform.localRotation=Quaternion.identity;
            motor.transform.localScale=Vector3.one;
            r.Find("HoodPivot").localRotation=Quaternion.identity;
            r.Find("Poses/Lift_Harness").localPosition=V(.90f,1.59f,1.48f);
            r.Find("Poses/End_Harness").localPosition=V(1.75f,.805f,1.48f);
            Node(r.Find("Poses"),"Above_Tray01",V(1.75f,1.59f,1.48f));
            if(Exists(PrefabFile))throw new IOException(PrefabFile);
            var prefab=PrefabUtility.SaveAsPrefabAsset(clone,PrefabFile,out bool ok);
            if(!ok || !prefab)throw new IOException("无法保存精细工位。");
            Object.DestroyImmediate(clone);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            Lighting();
            if(Exists(SceneFile) || !EditorSceneManager.SaveScene(scene,SceneFile))
                throw new IOException("测试场景未保存。");
            Undo.RegisterCreatedObjectUndo(instance,"Add V8 workshop instance");
            Selection.activeGameObject=instance;
            var sv=SceneView.lastActiveSceneView;
            if(sv!=null) sv.LookAt(V(.02f,1,1.64f),Quaternion.Euler(18,-12,0),2.75f,false,true);
            Debug.Log("V8 已保存 "+SceneFile+" 和 "+PrefabFile);
        }

        static Transform Node(Transform p,string name,Vector3 xyz)
        {
            Transform t=new GameObject(name).transform;
            t.SetParent(p,false); t.localPosition=xyz; return t;
        }
        static void Lighting()
        {
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.72f,.77f,.85f);
            RenderSettings.reflectionIntensity=.35f;
            var sun=Node(null,"B_TestLight",Vector3.up*4).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional; sun.transform.rotation=Quaternion.Euler(51,-23,0);
            sun.intensity=1.07f; sun.shadows=LightShadows.Soft; sun.shadowStrength=.65f;
            var cam=Node(null,"B_PreviewCamera",V(.85f,2.13f,-2.44f)).gameObject.AddComponent<Camera>();
            cam.tag="MainCamera"; cam.nearClipPlane=.035f; cam.farClipPlane=30;
            cam.transform.LookAt(V(.095f,.965f,1.55f)); cam.fieldOfView=45;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=new Color(.16f,.21f,.26f);
        }

        [MenuItem(Menu+"4  在场景视图查看发动机")]
        static void Focus()
        {
            if(EditorIssue()!=null || SceneManager.GetActiveScene().path!=SceneFile) {Notice("请先打开精细版测试场景。");return;}
            var item=GameObject.Find("PF_Workbay/EngineRoot");
            if(!item) return;
            var sv=EditorWindow.GetWindow<SceneView>();
            sv.Focus(); sv.LookAt(item.transform.position+Vector3.up*.30f,Quaternion.Euler(28,-32,0),.72f,false,true);
        }
        [MenuItem(Menu + "2  预览/1  开盖")]
        static void Hood()=>Preview(1);
        [MenuItem(Menu + "2  预览/2  整机抬起")]
        static void Lift()=>Preview(2);
        [MenuItem(Menu + "2  预览/3  横移至工作台上方")]
        static void Above()=>Preview(3);
        [MenuItem(Menu + "2  预览/4  整机落座")]
        static void Seat()=>Preview(4);
        [MenuItem(Menu + "2  预览/5  两排线束抬起")]
        static void Detach()=>Preview(5);
        [MenuItem(Menu + "2  预览/6  横移至一号盘上方")]
        static void OverTray()=>Preview(6);
        [MenuItem(Menu + "2  预览/7  线束入一号盘")]
        static void Park()=>Preview(7);
        [MenuItem(Menu + "3  复位到初始姿态")]
        static void ResetPose()=>Preview(0);

        static void Preview(int step)
        {
            try { SetStep(step); }
            catch(Exception e){ Notice(e.Message); }
        }
        internal static void SetStep(int step)
        {
            string error=EditorIssue();
            if(error!=null) throw new InvalidOperationException(error);
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=SceneFile) throw new InvalidOperationException("请先打开 "+SceneFile);
            var matches=scene.GetRootGameObjects().Where(x=>x.name==RootName).ToArray();
            if(matches.Length!=1 || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(matches[0])!=PrefabFile)
                throw new InvalidOperationException("找不到唯一的原始工位实例。");
            var root=matches[0].transform;
            Transform Get(string p) => root.Find(p) ?? throw new InvalidOperationException("缺少 "+p);
            var hood=Get("HoodPivot"); var engine=Get("EngineRoot"); var harness=Get("EngineRoot/Part_Harness");
            var poses=Get("Poses");
            var paths=new[]{"End_Hood","Lift_Engine","Above_Bench","End_Engine","Lift_Harness","Above_Tray01","End_Harness"};
            var targets=paths.Select(p=>Get("Poses/"+p)).ToArray();
            var moving=new[]{hood,engine,harness};
            var original=moving.Select(t=>PrefabUtility.GetCorrespondingObjectFromSource(t)).ToArray();
            if(original.Any(t=>!t) || poses.parent!=root || step<0 || step>7)
                throw new InvalidOperationException("工位结构异常，请检查预制体引用。");
            Undo.IncrementCurrentGroup(); int id=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("V8 pose "+step);
            Undo.RecordObjects(moving,"V8 pose "+step);
            for(int k=0;k<moving.Length;k++){
                moving[k].localPosition=original[k].localPosition;
                moving[k].localRotation=original[k].localRotation;
            }
            void To(Transform t,int index) => t.SetPositionAndRotation(targets[index].position,targets[index].rotation);
            if(step>0) To(hood,0);
            if(step>1) To(engine,Math.Min(3,step-1));
            if(step>4) To(harness,step-1);
            foreach(var t in moving) PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(id);
            EditorSceneManager.MarkSceneDirty(scene);
            SceneView.RepaintAll();
        }
    }
}
#endif
