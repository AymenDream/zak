using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Zak.EditorTools
{
    /// <summary>
    /// À la première ouverture du projet : crée la scène du jeu, l'ajoute à la liste de build
    /// et règle l'iPhone en mode portrait. Peut être relancé depuis le menu Zak.
    /// </summary>
    [InitializeOnLoad]
    static class ZakSetup
    {
        const string ScenePath = "Assets/Scenes/Zak.unity";

        static ZakSetup()
        {
            if (!File.Exists(ScenePath)) EditorApplication.delayCall += CreateScene;
        }

        [MenuItem("Zak/Créer ou réparer la scène du jeu")]
        static void CreateScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Zak").AddComponent<ZakGame>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Zak";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            IncludeShader("Standard");
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("Zak : scène prête. Appuie sur Play pour jouer.");
        }

        /// <summary>Les matériaux sont créés par code : on force l'inclusion du shader dans le build iPhone.</summary>
        static void IncludeShader(string name)
        {
            var shader = Shader.Find(name);
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (shader == null || gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
        }
    }
}
