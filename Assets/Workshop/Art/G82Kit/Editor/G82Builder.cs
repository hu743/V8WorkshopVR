// B1 | Unity 2022.3, Built-in. Editor only. BMW M4 G82 by hang0611-code, CC BY 4.0. See G82Kit/Credits.txt.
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
    public static class G82Builder
    {
        const string Art = "Assets/Workshop/Art";
        const string Data = Art + "/G82_Workbay";
        const string Tests = "Assets/Workshop/Tests/B";
        const string SceneFile = Tests + "/B_Workbay_G82.unity";
        const string PrefabFile = Data + "/PF_Workbay.prefab";
        const string RootName = "PF_Workbay";
        const string Menu = "Workshop B/G82/";
        const int Ink=0, Steel=1, Ice=2, Paint=3, Gold=4, Slate=5, Glow=6;
        static Vector3 V(float x, float y, float z) => new Vector3(x,y,z);
        static readonly Vector3 Hinge = V(-.78f,.950f,2.197f);
        static readonly Vector3 Motor = V(-.78f,.211f,1.59f);
        static readonly Vector3 Cable = V(0,.513f,0);

        [MenuItem(Menu + "1  生成 BMW 车间")]
        public static void Generate()
        {
            try {
                string problem = Blocker();
                if (problem != null) { Notice(problem); return; }
                if (!EditorUtility.DisplayDialog("B1 工位",
                    "将切换到全新的 B_Workbay_G82 测试场景，创建 PF_Workbay 和独立美术资源。\n\n当前场景不会被写入。已有同名作品时会停止。",
                    "生成并打开","取消")) return;
                Create();
                Notice("已创建 B_Workbay_G82 和 PF_Workbay。\n选择「游戏」查看全景，使用 Workshop B 菜单预览动作。\n交接前请复位。");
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
            if (!AssetDatabase.LoadAssetAtPath<Mesh>(Kit+"G82Body.asset") || !AssetDatabase.LoadAssetAtPath<Mesh>(Kit+"G82Hood.asset") || !AssetDatabase.LoadAssetAtPath<Shader>(Kit+"G82Finish.shader"))
                return "缺少 G82 资源，请确认导入了整个包。";
            if (Exists(SceneFile) || Exists(PrefabFile) || Exists(Data))
                return "已有同名场景、预制体或资源目录，已停止，未覆盖。\n如已生成，请使用 Workshop B → G82 → 打开已有 B 场景。";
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
            if (!File.Exists(SceneFile)) { Notice("请先生成 B1 测试场景。"); return; }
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
        static Transform Node(Transform parent,string name,Vector3 p)
        {
            Transform t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=p;
            return t;
        }
        static void SaveNew(Object obj,string path)
        {
            if(Exists(path)) throw new IOException("已存在 " + path);
            AssetDatabase.CreateAsset(obj,path);
            if(!AssetDatabase.Contains(obj)) throw new IOException("无法创建 " + path);
        }
        static Material[] Palette()
        {
            string[] names={"Graphite","Alloy","Porcelain","AtlanticBlue","SignalOrange","Concrete","LightStrip"};
            string[] hex={"192431","91A4B5","E1EBEF","1263BB","FF941F","536676","D8F6FF"};
            float[] gloss={.25f,.5f,.38f,.62f,.36f,.15f,.3f};
            var m=new Material[names.Length];
            for(int i=0;i<names.Length;i++) {
                Color c;
                if(!ColorUtility.TryParseHtmlString("#"+hex[i],out c)) throw new Exception("Palette");
                m[i]=new Material(Shader.Find("Standard")){name="B1_"+names[i],color=c};
                m[i].SetFloat("_Glossiness",gloss[i]);
                m[i].SetFloat("_Metallic",i==Steel?.34f:i==Paint?.18f:0f);
                if(i==Glow){ m[i].EnableKeyword("_EMISSION"); m[i].SetColor("_EmissionColor",c*.8f); }
                SaveNew(m[i],Data+"/"+m[i].name+".mat");
            }
            return m;
        }
        internal static void Create()
        {
            string blocker=Blocker();
            if(blocker!=null) throw new InvalidOperationException(blocker);
            Folder(Art); Folder(Tests); Folder(Data);
            Material[] m=Palette();
            Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            if(!scene.IsValid() || scene!=SceneManager.GetActiveScene() || !string.IsNullOrEmpty(scene.path))
                throw new InvalidOperationException("新测试场景不可用。");
            Transform root=Node(null,RootName,Vector3.zero);
            Garage(root,m); Car(root,m); Workbench(root,m); Engine(root,m);
            Transform poses=Node(root,"Poses",Vector3.zero);
            Node(poses,"End_Hood",Hinge).localRotation=Quaternion.Euler(88,0,0);
            Node(poses,"Lift_Engine",V(-.78f,1.30f,1.59f));
            Node(poses,"Above_Bench",V(.90f,1.30f,1.48f));
            Node(poses,"End_Engine",V(.90f,.78f,1.48f));
            Node(poses,"Lift_Harness",V(.90f,1.59f,1.48f));
            Node(poses,"End_Harness",V(1.75f,.828f,1.48f));
            if(Exists(PrefabFile)) throw new IOException(PrefabFile);
            bool ok;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,PrefabFile,out ok);
            if(!ok || !prefab) throw new IOException("预制体保存失败。");
            Object.DestroyImmediate(root.gameObject);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            Lighting();
            if(Exists(SceneFile) || !EditorSceneManager.SaveScene(scene,SceneFile))
                throw new IOException("测试场景未保存。");
            Undo.RegisterCreatedObjectUndo(instance,"Add B workbay instance");
            Selection.activeGameObject=instance;
            var sv=SceneView.lastActiveSceneView;
            if(sv!=null) sv.LookAt(V(.02f,1,1.64f),Quaternion.Euler(18,-12,0),2.75f,false,true);
            Debug.Log("B1 已保存 "+SceneFile+" 和 "+PrefabFile);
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

        // Geometry is batched per moving group, with one submesh per shared material.
        sealed class Shape
        {
            readonly List<Vector3> points=new List<Vector3>();
            readonly SortedDictionary<int,List<int>> faces=new SortedDictionary<int,List<int>>();
            List<int> Face(int mat)
            {
                if(!faces.TryGetValue(mat,out var f)) faces.Add(mat,f=new List<int>());
                return f;
            }
            void Quad(int mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int n=points.Count;
                points.Add(a);points.Add(b);points.Add(c);points.Add(d);
                Face(mat).AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            void Tri(int mat,Vector3 a,Vector3 b,Vector3 c)
            {
                int n=points.Count; points.Add(a);points.Add(b);points.Add(c);
                Face(mat).AddRange(new[]{n,n+1,n+2});
            }
            public void Box(int mat,float x,float y,float z,float w,float h,float d,float ax=0,float ay=0,float az=0)
            {
                Quaternion q=Quaternion.Euler(ax,ay,az);
                var p=V(x,y,z);var a=q*V(w/2,0,0);var b=q*V(0,h/2,0);var c=q*V(0,0,d/2);
                Quad(mat,p-a-b-c,p-a+b-c,p+a+b-c,p+a-b-c);
                Quad(mat,p-a-b+c,p+a-b+c,p+a+b+c,p-a+b+c);
                Quad(mat,p-a-b-c,p+a-b-c,p+a-b+c,p-a-b+c);
                Quad(mat,p-a+b-c,p-a+b+c,p+a+b+c,p+a+b-c);
                Quad(mat,p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c);
                Quad(mat,p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c);
            }
            // Closed octagonal cross-section, lofted front to back.
            public void Loft(int mat,float x,float z1,float y1,float w1,float h1,
                              float z2,float y2,float w2,float h2,float chamfer=.23f)
            {
                Vector3[] Ring(float z,float y,float w,float h) {
                    float a=w/2,b=h/2,c=Mathf.Min(a*.45f,b*chamfer);
                    return new[]{V(x-a+c,y-b,z),V(x-a,y-b+c,z),V(x-a,y+b-c,z),V(x-a+c,y+b,z),
                                 V(x+a-c,y+b,z),V(x+a,y+b-c,z),V(x+a,y-b+c,z),V(x+a-c,y-b,z)};
                }
                var f=Ring(z1,y1,w1,h1);var r=Ring(z2,y2,w2,h2);
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    Tri(mat,V(x,y1,z1),f[i],f[j]); Tri(mat,V(x,y2,z2),r[j],r[i]);
                    Quad(mat,f[i],r[i],r[j],f[j]);
                }
            }
            public void Rod(int mat,Vector3 a,Vector3 b,float radius,int sides=16)
            {
                var axis=(b-a).normalized;
                var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.95f?Vector3.forward:Vector3.up).normalized;
                var v=Vector3.Cross(axis,u);
                Vector3 At(int i){float t=2*Mathf.PI*i/sides;return radius*(u*Mathf.Cos(t)+v*Mathf.Sin(t));}
                for(int i=0;i<sides;i++){
                    var p=At(i);var q=At(i+1);
                    Quad(mat,a+p,a+q,b+q,b+p);
                    Tri(mat,a,a+q,a+p); Tri(mat,b,b+p,b+q);
                }
            }
            public Transform Finish(Transform parent,string name,Material[] m,Vector3 pos=default)
            {
                var t=Node(parent,name,pos);
                var mesh=new Mesh{name="B1_"+name};
                mesh.SetVertices(points); mesh.subMeshCount=faces.Count;
                int sub=0;
                foreach(var pair in faces)mesh.SetTriangles(pair.Value,sub++);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                SaveNew(mesh,Data+"/"+mesh.name+".asset");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=faces.Keys.Select(i=>m[i]).ToArray();
                return t;
            }
        }

        static void Garage(Transform root,Material[] m)
        {
            var g=new Shape();
            g.Box(Slate,0,-.05f,2.1f,6,.10f,8.2f);
            for(int i=-2;i<=2;i++){
                g.Box(Ink,i,.001f,2.1f,.007f,.002f,8.2f);
                g.Box(Ink,0,.001f,i+1,6,.002f,.007f);
            }
            foreach(float x in new[]{-1.84f,.39f-.02f,2.33f})
                g.Box(Gold,x,.003f,3.16f,.035f,.003f,5.24f);
            for(int i=0;i<2;i++){
                float x=i==0?-1.84f:2.33f;
                g.Box(Gold,x+(i==0?.22f:-.22f),.003f,.54f,.475f,.003f,.036f);
            }
            // Industrial back wall, sectional door, guards and cabinet.
            g.Box(Ice,0,1.66f,6.230f,6,3.32f,.10f);
            g.Box(Slate,0,.604f,6.155f,6,1.20f,.06f);
            g.Box(Paint,0,1.31f,6.148f,6,.22f,.07f);
            g.Box(Gold,0,1.47f,6.140f,6,.035f,.05f);
            g.Box(Ink,-.78f,1.39f,6.080f,2.82f,2.78f,.12f);
            for(int i=0;i<13;i++)g.Box(Steel,-.78f,.12f+i*.202f,6.002f,2.52f,.188f,.045f);
            for(int i=-1;i<2;i++)g.Box(Ink,-.78f+i*.79f,1.94f,5.962f,.71f,.146f,.05f);
            g.Box(Gold,-.78f,2.63f,5.960f,2.54f,.06f,.05f);
            for(int i=-1;i<=1;i++){
                float x=i==0?.57f:2.74f*i;
                g.Box(Ink,x,1.64f,5.970f,.165f,3.28f,.25f);
                g.Box(Steel,x,1.66f,5.825f,.10f,3.18f,.05f);
                g.Box(Gold,x,.46f,5.815f,.20f,.91f,.096f);
                for(int j=0;j<4;j++)g.Box(Ink,x,.15f+j*.188f,5.758f,.21f,.078f,.025f,0,0,22);
            }
            foreach(int side in new[]{-1,1}){
                g.Box(Steel,side*3.03f,1.62f,2.44f,.11f,3.24f,7.50f);
                g.Box(Slate,side*2.962f,.59f,2.44f,.04f,1.18f,7.50f);
                g.Box(Paint,side*2.955f,1.31f,2.44f,.05f,.22f,7.50f);
                g.Box(Gold,side*2.95f,1.47f,2.44f,.05f,.035f,7.50f);
                for(int i=0;i<3;i++)g.Box(Ink,side*2.90f,1.645f,.5f+1.54f*i,.13f,3.29f,.15f);
            }
            g.Box(Slate,0,3.30f,4.53f,6,.09f,3.37f);
            g.Box(Ink,0,3.04f,3.56f,6,.23f,.18f);
            for(int i=0;i<3;i++)g.Box(Glow,-1.85f+1.85f*i,3.04f,3.46f,1.64f,.065f,.03f);
            g.Box(Slate,1.94f,1.56f,3.98f,2.12f,3.12f,.15f);
            g.Box(Ink,.88f,1.56f,3.95f,.122f,3.13f,.18f);
            g.Box(Steel,.64f,1.54f,5.05f,.12f,3.08f,2.10f);
            g.Box(Ink,1.61f,.50f,3.45f,1.79f,.88f,.64f);
            g.Box(Steel,1.61f,.98f,3.44f,1.90f,.09f,.69f);
            for(int i=0;i<2;i++)for(int j=0;j<4;j++){
                float x=1.18f+.86f*i,y=.205f+.202f*j;
                g.Box(Paint,x,y,3.11f,.82f,.18f,.06f);
                g.Box(Steel,x,y+.051f,3.065f,.59f,.032f,.04f);
            }
            g.Box(Ink,1.63f,1.836f,3.786f,1.86f,1.46f,.16f);
            g.Box(Slate,1.63f,1.84f,3.695f,1.74f,1.333f,.032f);
            g.Box(Glow,1.63f,2.486f,3.64f,1.72f,.042f,.052f);
            for(int k=0;k<3;k++)g.Box(Ink,1.63f,1.35f+k*.41f,3.666f,1.7f,.036f,.034f);
            for(int k=0;k<6;k++){
                float x=.99f+.135f*k, end=2.19f-.054f*k;
                g.Box(Ice,x,(2.20f+end-.58f)/2,3.608f,.038f,2.20f-end+.58f,.036f);
                g.Rod(Ice,V(x,2.20f,3.58f),V(x,2.20f,3.634f),.061f,8);
                g.Rod(Slate,V(x,2.20f,3.57f),V(x,2.20f,3.584f),.03f,8);
                g.Box(Gold,x,end-.53f,3.607f,.056f,.16f,.048f);
            }
            for(int i=0;i<3;i++){
                float x=1.925f+i*.19f;
                g.Box(Gold,x,1.817f,3.59f,.058f,.57f,.041f);
                g.Box(Steel,x,2.116f,3.59f,.15f,.09f,.09f);
            }
            // Large graphic bay identification 01, made of strokes (no external font).
            g.Box(Paint,1.62f,2.775f,3.72f,1.75f,.362f,.128f);
            foreach(int s in new[]{-1,1}){
                g.Box(Ice,1.45f+s*.079f,2.775f,3.633f,.04f,.236f,.04f);
                g.Box(Ice,1.45f,2.775f+s*.098f,3.635f,.128f,.04f,.036f);
            }
            g.Box(Ice,1.74f,2.775f,3.633f,.05f,.236f,.04f);
            g.Box(Ice,1.707f,2.865f,3.634f,.09f,.04f,.04f,0,0,20);
            for(int j=0;j<3;j++)g.Box(Gold,2.08f+j*.12f,2.775f,3.63f,.065f,.25f,.045f,0,0,-24);
            g.Finish(root,"Garage",m);
        }

        const string Kit = "Assets/Workshop/Art/G82Kit/";
        static void Car(Transform root,Material[] m)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Kit+"G82Finish.shader");
            string[] names={"Sapphire","Rubber","Glass","Alloy","Bright","MBlue","LED","Ruby","Trim"};
            string[] colours={"161B22","131820","18202A","556170","C7D1D9","007CDC","C9EEFF","B21422","121820"};
            float[] reflections={.85f,.025f,.90f,.34f,.87f,.45f,.3f,.46f,.24f};
            var paint=new Material[names.Length];
            for(int i=0;i<names.Length;i++) {
                var mat=paint[i]=new Material(shader){name="M4_"+names[i]};
                ColorUtility.TryParseHtmlString("#"+colours[i],out Color c);
                mat.SetColor("_Color",c);mat.SetFloat("_Coat",reflections[i]);
                mat.SetFloat("_Light",i==6?1.12f:i==7?.18f:0);
                SaveNew(mat,Data+"/"+mat.name+".mat");
            }
            void Install(Transform t,string meshName,int[] slots) {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Kit+meshName+".asset");
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=slots.Select(i=>paint[i]).ToArray();
            }
            var body=Node(root,"CarBody",V(-.78f,0,3.20f));
            Install(body,"G82Body",new[]{0,1,2,3,4,5,6,7,8});
            var pivot=Node(root,"HoodPivot",Hinge);
            Install(Node(pivot,"HoodMesh",Vector3.zero),"G82Hood",new[]{0,1});
            Node(pivot,"Cue_Hood",V(0,-.135f,-1.157f));
            // Independent lining and accessories. Keep the swept volume of the V8 clear.
            var liner=new Shape();
            liner.Box(Ink,0,.204f,0,1.24f,.014f,1.032f);
            liner.Box(Ink,0,.475f,-.508f,1.23f,.54f,.034f);
            liner.Box(Slate,0,.741f,-.51f,1.21f,.022f,.049f);
            liner.Box(Ink,0,.525f,.526f,1.39f,.66f,.046f);
            liner.Box(Slate,0,.845f,.515f,1.38f,.039f,.088f);
            for(int s=-1;s<=1;s+=2) {
                liner.Box(Ink,s*.576f,.485f,.01f,.14f,.552f,.983f);
                liner.Box(Slate,s*.545f,.731f,.18f,.116f,.088f,.53f);
                liner.Box(Ink,s*.592f,.804f,.143f,.188f,.049f,.56f);
                liner.Box(Ink,s*.568f,.732f,-.221f,.152f,.048f,.286f);
                liner.Rod(Steel,V(s*.553f,.82f,.21f),V(s*.553f,.846f,.21f),.079f,24);
                liner.Rod(Ink,V(s*.553f,.847f,.21f),V(s*.553f,.864f,.21f),.042f);
                liner.Rod(Slate,V(s*.459f,.462f,-.406f),V(s*.459f,.535f,.435f),.024f);
                for(int k=0;k<4;k++)liner.Box(Steel,s*.557f,.759f,-.30f+k*.042f,.089f,.008f,.015f);
                liner.Box(Ink,s*.535f,.728f,-.43f,.145f,.051f,.135f);
                liner.Rod(s==1?Paint:Gold,V(s*.536f,.75f,-.429f),V(s*.536f,.771f,-.429f),.041f);
                liner.Box(Slate,s*.083f,.742f,-.517f,.08f,.035f,.052f);
            }
            liner.Finish(body,"EngineBay",m,V(0,0,-1.61f));
            var pad=new Shape();
            pad.Loft(Ink,0,-1.038f,-.206f,.75f,.018f,-.176f,-.078f,.956f,.025f);
            for(int s=-1;s<=1;s+=2)
                pad.Rod(Slate,V(s*.366f,-.217f,-1.03f),V(s*.468f,-.097f,-.175f),.014f,8);
            for(int s=-1;s<=1;s+=2){
                pad.Rod(Ink,V(s*.36f,-.221f,-.946f),V(s*.227f,-.157f,-.54f),.018f,10);
                pad.Rod(Ink,V(s*.227f,-.157f,-.54f),V(s*.426f,-.111f,-.22f),.018f,10);
                pad.Rod(Ink,V(s*.38f,-.216f,-.984f),V(s*.415f,-.226f,-.948f),.016f);
            }
            pad.Box(Ink,0,-.221f,-1.01f,.636f,.018f,.037f);
            pad.Box(Ink,0,-.097f,-.219f,.79f,.016f,.045f);
            pad.Box(Steel,0,-.229f,-1.008f,.165f,.01f,.067f);
            pad.Finish(pivot,"HoodLiner",m,V(0,.008f,0));
        }
        static void Workbench(Transform root,Material[] m)
        {
            var t=new Shape();
            t.Box(Ink,1.118f,.678f,1.48f,1.766f,.111f,.956f);
            t.Box(Steel,1.118f,.747f,1.48f,1.80f,.036f,.974f);
            t.Box(Gold,1.118f,.70f,.994f,1.787f,.03f,.02f);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++){
                float x=.318f+i*1.6f,z=1.079f+j*.799f;
                t.Box(Paint,x,.335f,z,.097f,.643f,.095f);
                t.Box(Ink,x,.028f,z,.139f,.056f,.143f);
            }
            t.Box(Slate,1.118f,.18f,1.48f,1.64f,.07f,.813f);
            t.Box(Ink,1.576f,.407f,1.48f,.54f,.39f,.69f);
            for(int i=0;i<3;i++){
                t.Box(Paint,1.576f,.281f+i*.124f,1.124f,.50f,.107f,.048f);
                t.Box(Ice,1.576f,.302f+i*.124f,1.088f,.269f,.015f,.038f);
            }
            t.Box(Ink,.70f,.7725f,1.48f,.792f,.015f,.819f);
            foreach(int s in new[]{-1,1}) {
                t.Box(Gold,.70f+s*.379f,.783f,1.48f,.024f,.015f,.798f);
                t.Box(Gold,.70f,.783f,1.48f+s*.395f,.744f,.015f,.014f);
            }
            t.Finish(root,"Bench",m,V(.20f,0,0));
            var tray=new Shape();
            tray.Box(Ink,0,.015f,0,.671f,.030f,.724f);
            for(int s=-1;s<=1;s+=2) {
                tray.Box(Gold,s*.32f,.053f,0,.03f,.062f,.725f);
                tray.Box(Gold,0,.053f,s*.345f,.611f,.062f,.035f);
            }
            tray.Box(Gold,0,-.089f,-.514f,.20f,.153f,.045f);
            tray.Box(Ink,0,-.09f,-.539f,.027f,.111f,.009f);
            tray.Box(Ink,-.016f,-.047f,-.54f,.047f,.022f,.01f,0,0,26);
            tray.Box(Ink,0,-.139f,-.54f,.07f,.017f,.011f);
            tray.Finish(root.Find("Bench"),"Tray_01",m,V(1.55f,.765f,1.48f));
        }
        static void Engine(Transform root,Material[] m)
        {
            var e=Node(root,"EngineRoot",Motor);
            var block=new Shape();
            block.Loft(Slate,0,-.302f,.097f,.384f,.194f,.304f,.097f,.384f,.194f);
            block.Box(Steel,0,.22f,0,.422f,.169f,.58f);
            block.Box(Ink,0,.36f,0,.294f,.233f,.536f);
            foreach(int s in new[]{-1,1}){
                block.Box(Steel,s*.203f,.298f,0,.185f,.277f,.601f,0,0,-s*31);
                block.Box(Paint,s*.233f,.415f,0,.177f,.063f,.578f,0,0,-s*20);
                for(int k=0;k<4;k++){
                    float z=-.177f+k*.118f;
                    block.Rod(Steel,V(0,.506f,z),V(s*.186f,.42f,z),.043f,12);
                    block.Rod(Slate,V(s*.268f,.331f,z),V(s*.341f,.25f,z),.031f,10);
                    block.Rod(Slate,V(s*.341f,.25f,z),V(s*.294f,.124f,z),.031f,10);
                }
                block.Rod(Slate,V(s*.294f,.124f,-.244f),V(s*.294f,.124f,.257f),.048f);
                block.Rod(Ink,V(s*.161f,.268f,-.354f),V(s*.161f,.268f,-.301f),.081f,20);
                block.Rod(Steel,V(s*.161f,.268f,-.363f),V(s*.161f,.268f,-.352f),.047f);
            }
            block.Box(Slate,0,.508f,0,.106f,.074f,.395f); foreach(int sx in new[]{-1,1}) foreach(int sz in new[]{-1,1}) block.Box(Ink,.19f*sx,.465f,.245f*sz,.036f,.052f,.04f);
            block.Rod(Ink,V(0,.133f,-.367f),V(0,.133f,-.30f),.124f,24);
            block.Rod(Steel,V(0,.133f,-.375f),V(0,.133f,-.364f),.086f);
            block.Rod(Slate,V(0,.133f,-.38f),V(0,.133f,-.372f),.04f);
            block.Finish(e,"Base",m);
            Node(e,"Cue_Engine",V(0,.558f,-.155f));
            var h=Node(e,"Part_Harness",Cable);
            var leads=new Shape();
            for(int s=-1;s<=1;s+=2){
                float z=.245f*s;
                leads.Rod(Gold,V(-.21f,0,z),V(.21f,0,z),.014f,10);
                for(int k=0;k<6;k++){
                    float x=-.19f+k*.076f;
                    leads.Box(k==0||k==5?Ink:Gold,x,0,z,.037f,.044f,.042f);
                }
            }
            leads.Finish(h,"Harness_Placeholder",m);
            Node(h,"Cue_Harness",V(0,.025f,-.245f));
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
        [MenuItem(Menu + "2  预览/6  线束入一号盘")]
        static void Park()=>Preview(6);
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
            var paths=new[]{"End_Hood","Lift_Engine","Above_Bench","End_Engine","Lift_Harness","End_Harness"};
            var targets=paths.Select(p=>Get("Poses/"+p)).ToArray();
            var moving=new[]{hood,engine,harness};
            var original=moving.Select(t=>PrefabUtility.GetCorrespondingObjectFromSource(t)).ToArray();
            if(original.Any(t=>!t) || poses.parent!=root || step<0 || step>6)
                throw new InvalidOperationException("工位结构异常，请检查预制体引用。");
            Undo.IncrementCurrentGroup(); int id=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("B1 pose "+step);
            Undo.RecordObjects(moving,"B1 pose "+step);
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
