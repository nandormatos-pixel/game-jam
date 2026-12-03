using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.CreatureLab
{
    [CustomEditor(typeof(EelProfile))]
    internal sealed class CreatureProfileEditor : Editor
    {
        private const string Lab = "Assets/CreatureLab/CreatureLab.unity";
        private const string MaterialPath = "Assets/CreatureLab/Materials/Eel.mat";
        private const string Pending = "CreatureLab.PreviewProfile";

        [InitializeOnLoadMethod]
        private static void Listen() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var profile = (EelProfile)target;
            EditorGUILayout.Space();
            if (GUILayout.Button("Duplicar perfil…")) SaveCopy(profile,false);
            if (GUILayout.Button("Crear variante por semilla…")) SaveCopy(profile,true);
            if (GUILayout.Button("Previsualizar en CreatureLab")) Preview(profile);
            if (GUILayout.Button("Guardar prefab visual…"))
            {
                string path = EditorUtility.SaveFilePanelInProject("Guardar prefab visual",profile.name,"prefab",
                    "El prefab contiene la representación visual.","Assets/CreatureLab/Prefabs");
                if (path.Length > 0) Selection.activeObject = CreatePrefab(profile,path);
            }
        }

        private static void SaveCopy(EelProfile profile,bool vary)
        {
            string path = EditorUtility.SaveFilePanelInProject("Guardar perfil",profile.name + " variante","asset",
                "El original conserva sus valores.","Assets/CreatureLab/Profiles");
            if (path.Length == 0) return;
            var copy = Instantiate(profile);
            if (vary)
            {
                copy.seed = unchecked(copy.seed+1);
                var random = new System.Random(copy.seed);
                float Factor() => Mathf.Lerp(.88f,1.12f,(float)random.NextDouble());
                copy.length = Mathf.Clamp(copy.length*Factor(),2f,7f);
                copy.thickness = Mathf.Clamp(copy.thickness*Factor(),.18f,.65f);
                copy.headLength = Mathf.Clamp(copy.headLength*Factor(),.6f,1.4f);
                copy.eyeSize = Mathf.Clamp(copy.eyeSize*Factor(),.55f,1.5f);
                copy.finSize = Mathf.Clamp(copy.finSize*Factor(),0f,1.5f);
                copy.tentacleLength = Mathf.Clamp(copy.tentacleLength*Factor(),.45f,2.8f);
                copy.flexibility = Mathf.Clamp01(copy.flexibility*Factor());
                copy.frequency = Mathf.Clamp(copy.frequency*Factor(),.1f,2.5f);
                copy.amplitude = Mathf.Clamp(copy.amplitude*Factor(),0f,65f);
                float tint = (float)(random.NextDouble()-.5)*.12f;
                copy.back = Tint(copy.back,tint);
                copy.flank = Tint(copy.flank,tint);
                copy.belly = Tint(copy.belly,tint);
                copy.fin = Tint(copy.fin,tint);
                copy.iris = Tint(copy.iris,tint);
                copy.emission = Tint(copy.emission,tint);
            }
            AssetDatabase.CreateAsset(copy,path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = copy;
        }

        private static Color Tint(Color color,float shift)
        {
            Color.RGBToHSV(color,out float hue,out float saturation,out float value);
            Color output = Color.HSVToRGB(Mathf.Repeat(hue+shift,1f),saturation,value);
            output.a = color.a;
            return output;
        }

        public static GameObject CreatePrefab(EelProfile profile,string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material) throw new System.InvalidOperationException("Falta el material visual de CreatureLab.");
            var root = new GameObject(profile.name);
            root.SetActive(false);
            try
            {
                var visual = root.AddComponent<EelVisual>();
                visual.SetRuntimeProfile(profile);
                root.GetComponent<MeshRenderer>().sharedMaterial = material;
                root.AddComponent<CreaturePixelation>().PixelatedEnabled = false;
                root.SetActive(true);
                return PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { DestroyImmediate(root); }
        }

        private static void Preview(EelProfile profile)
        {
            if (EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().path == Lab) ApplyPreview(profile);
                else EditorUtility.DisplayDialog("CreatureLab","Detén Play para abrir la escena de laboratorio.","Aceptar");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (SceneManager.GetActiveScene().path != Lab) EditorSceneManager.OpenScene(Lab);
            SessionState.SetString(Pending,AssetDatabase.GetAssetPath(profile));
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            string path = SessionState.GetString(Pending,"");
            SessionState.EraseString(Pending);
            if (path.Length > 0 && SceneManager.GetActiveScene().path == Lab)
                ApplyPreview(AssetDatabase.LoadAssetAtPath<EelProfile>(path));
        }

        private static void ApplyPreview(EelProfile profile)
        {
            var visual = Object.FindFirstObjectByType<EelVisual>();
            if (!visual || !profile) return;
            visual.SetRuntimeProfile(profile);
            Selection.activeGameObject = visual.gameObject;
        }
    }
}
