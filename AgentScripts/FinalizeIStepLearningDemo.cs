using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>将演示控制器动画复制到教学目录，去除依赖原角色控制器的 AnimationEvent。</summary>
public static class FinalizeIStepLearningDemo
{
    /// <summary>只修改新增示例的资源，原动画资产保持不变。</summary>
    public static string Run()
    {
        const string folder = "Assets/_HoaxGames/iStep/Learning/Demo";
        if (!AssetDatabase.IsValidFolder(folder + "/Animations")) AssetDatabase.CreateFolder(folder, "Animations");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/FootIkLearning.controller");
        foreach (var child in controller.layers[0].stateMachine.states)
        {
            string path = folder + "/Animations/" + child.state.name + ".anim";
            var copy = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (copy == null)
            {
                copy = UnityEngine.Object.Instantiate((AnimationClip)child.state.motion);
                copy.name = child.state.name; AnimationUtility.SetAnimationEvents(copy, Array.Empty<AnimationEvent>());
                AssetDatabase.CreateAsset(copy, path);
            }
            child.state.motion = copy; EditorUtility.SetDirty(child.state);
        }
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        return "Demo clips copied with no legacy animation callbacks; originals unchanged.";
    }
}
