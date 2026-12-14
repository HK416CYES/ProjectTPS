using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IStepLearning;

/// <summary>通过 Pipeline 执行的持久化示例构建器，只编辑教学目录中的新增资源。</summary>
public static class BuildIStepLearningDemo
{
    private const string Root = "Assets/_HoaxGames/iStep/Learning";
    private const string Demo = Root + "/Demo";
    private const string Character = "Assets/_HoaxGames/iStep_Demo_URP/StarterAssets_Subset/ThirdPersonController/Character";
    /// <summary>创建并保存独立场景；完成后恢复原活动场景，不保存或丢弃其未保存内容。</summary>
    public static string Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Demo + "/FootIkLearning.unity") != null)
            throw new InvalidOperationException("示例已存在；拒绝覆盖，请通过明确的编辑流程修改。");
        EnsureFolder(Demo + "/Materials"); EnsureFolder(Demo + "/Prefabs"); EnsureFolder(Demo + "/Animations");
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            Material floor = Material("Floor", new Color(0.15f, 0.2f, 0.25f));
            Material step = Material("Steps", new Color(0.24f, 0.48f, 0.55f));
            Material newColor = Material("LearningCharacter", new Color(0.2f, 0.8f, 0.9f));
            Material oldColor = Material("OriginalCharacter", new Color(1, 0.55f, 0.2f));
            Cube("Ground", new Vector3(0, -0.15f, 10), new Vector3(8, 0.3f, 27), floor);
            foreach (float x in new[] { -1.5f, 1.5f })
            {
                Cube("Single foot support", new Vector3(x - 0.16f, 0.09f, 3), new Vector3(0.3f, 0.18f, 0.8f), step);
                for (int i = 0; i < 5; i++)
                {
                    float height = i * 0.12f + 0.02f;
                    Cube("Step " + i, new Vector3(x, height * 0.5f - 0.02f, 5.8f + i * 0.6f),
                        new Vector3(1.2f, height, 0.6f), step);
                }
                GameObject ramp = Cube("Slope 12 degrees", new Vector3(x, 0.3f, 12), new Vector3(1.2f, 0.2f, 4), step);
                ramp.transform.rotation = Quaternion.Euler(-12, 0, 0);
            }
            GameObject platform = Cube("Moving platform", new Vector3(0, 0.3f, 20), new Vector3(5, 0.3f, 2), step);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(Demo + "/FootIkLearning.controller");
            var layers = controller.layers; layers[0].iKPass = true; controller.layers = layers;
            AddState(controller, "Idle", Clip(Character + "/Animations/Stand--Idle.anim.fbx"));
            AddState(controller, "Walk", Clip(Character + "/Animations/Locomotion--Walk_N.anim.fbx"));
            AddState(controller, "Jump", Clip(Character + "/Animations/Jump--InAir.anim.fbx"));
            AddState(controller, "Crouch", Clip("Assets/Animatons/Julhiecio TPS Controller/Animations/Humanoid Animations/Crouched Animations/Crouched Idle.anim"));
            GameObject learning = MakeCharacter("Learning - modular IK", -1.5f, controller, newColor);
            var ik = learning.AddComponent<FootIkController>();
            ik.Settings.Probe.FootHeight = 0.09f; ik.Settings.Probe.MaxStepUp = 0.3f;
            ik.Settings.Body.MaxCorrection = 0.3f; ik.Settings.Motion.MaxAnkleAngle = 45;
            ik.ShowDetectionDebug = true;
            GameObject original = MakeCharacter("Original - leaning disabled", 1.5f, controller, oldColor);
            var legacy = original.AddComponent<HoaxGames.FootIK>();
            var serialized = new SerializedObject(legacy);
            SetFloat(serialized, "m_ikFootHeight", 0.09f); SetFloat(serialized, "m_ikMaxCorrection", 0.3f);
            SetFloat(serialized, "m_bodyPositionMaxCorrection", 0.3f); SetFloat(serialized, "m_maxAnkleRotationAdaptionAngle", 45);
            SetFloat(serialized, "m_slopeBendingUpwardsStrength", 0); SetFloat(serialized, "m_slopeBendingDownwardsStrength", 0);
            SetFloat(serialized, "m_moveLeaningStrength", 0); SetFloat(serialized, "m_moveSpineLeaningStrength", 0);
            serialized.FindProperty("m_slopeLeaningType").enumValueIndex = 0;
            serialized.FindProperty("m_shouldersCounteractSpineBending").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAssetAndConnect(learning, Demo + "/Prefabs/LearningCharacter.prefab", InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAssetAndConnect(original, Demo + "/Prefabs/OriginalComparison.prefab", InteractionMode.AutomatedAction);
            var camera = new GameObject("Demo Camera").AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.transform.position = new Vector3(5, 3.2f, -5);
            camera.transform.LookAt(new Vector3(0, 0.9f, 0)); camera.backgroundColor = new Color(0.08f, 0.1f, 0.14f);
            camera.clearFlags = CameraClearFlags.SolidColor; camera.gameObject.AddComponent<AudioListener>();
            var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.4f; light.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
            var director = new GameObject("Demo Controls").AddComponent<FootIkDemoDirector>();
            director.Learning = ik; director.Original = legacy; director.Platform = platform.transform; director.ViewCamera = camera;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, Demo + "/FootIkLearning.unity");
            AssetDatabase.SaveAssets();
            return "Created scene, two prefabs, controller and materials; original scene preserved.";
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }
    /// <summary>创建目录时交由 AssetDatabase 管理 meta。</summary>
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/'); string parent = path.Substring(0, split);
        EnsureFolder(parent); AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
    }
    /// <summary>创建与当前 URP 兼容的简单颜色材质。</summary>
    private static Material Material(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color); AssetDatabase.CreateAsset(material, Demo + "/Materials/" + name + ".mat");
        return material;
    }
    /// <summary>创建持久化的地形几何。</summary>
    private static GameObject Cube(string name, Vector3 position, Vector3 size, Material material)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.position = position; go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }
    /// <summary>选取资产中的真正动画，排除导入器预览片段。</summary>
    private static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
        .First(clip => !clip.name.StartsWith("__preview__"));
    /// <summary>新建状态机，不修改原控制器。</summary>
    private static void AddState(AnimatorController controller, string name, AnimationClip clip)
    {
        var copy = UnityEngine.Object.Instantiate(clip); copy.name = name;
        AnimationUtility.SetAnimationEvents(copy, Array.Empty<AnimationEvent>());
        AssetDatabase.CreateAsset(copy, Demo + "/Animations/" + name + ".anim");
        var state = controller.layers[0].stateMachine.AddState(name); state.motion = copy;
    }
    /// <summary>从现有模型构建新角色，所有渲染器使用示例颜色。</summary>
    private static GameObject MakeCharacter(string name, float x, RuntimeAnimatorController controller, Material material)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Character + "/Models/Armature.fbx");
        var go = UnityEngine.Object.Instantiate(model); go.name = name; go.transform.position = new Vector3(x, 0, 0);
        var animator = go.GetComponent<Animator>(); animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (Renderer renderer in go.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        return go;
    }
    /// <summary>仅设置本次新建的旧版对照组件。</summary>
    private static void SetFloat(SerializedObject target, string name, float value) => target.FindProperty(name).floatValue = value;
}
