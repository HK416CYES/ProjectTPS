using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using IStepLearning;

/// <summary>经 Pipeline 在 Play Mode 中逐模式采样，结果直接返回，不留下临时日志。</summary>
public static class VerifyIStepLearning
{
    /// <summary>检查七种模式的有限值、探测与平台事件，最后固定到脚高差模式便于截图。</summary>
    public static async Task<object> Run()
    {
        var director = UnityEngine.Object.FindFirstObjectByType<FootIkDemoDirector>();
        if (director == null) throw new InvalidOperationException("未找到教学演示场景。");
        director.AutoCycle = false;
        var summaries = new List<object>();
        var controller = director.Learning;
        int platformSteps = 0;
        Action<FootIkResult> listener = result => platformSteps++;
        for (int mode = 0; mode < 7; mode++)
        {
            director.SetMode(mode);
            float minimumWeight = 1;
            for (int sample = 0; sample < 20; sample++)
            {
                await Task.Delay(100);
                minimumWeight = Mathf.Min(minimumWeight, controller.LeftResult.Weight);
            }
            int queries = controller.QueryCount;
            if (queries == 0) throw new Exception("Animator IK 未执行；请检查后台运行和 IK Pass。");
            if (mode == 6) { platformSteps = 0; controller.FootstepStarted += listener; await Task.Delay(2000); controller.FootstepStarted -= listener; }
            if (!IkMath.IsFinite(controller.LeftResult.Position) || !IkMath.IsFinite(controller.RightResult.Position)
                || !IkMath.IsFinite(controller.BodyOffset)) throw new Exception("Non-finite output in mode " + mode);
            summaries.Add(new { mode, queries, ground = controller.Ground.IsValid,
                leftHit = controller.LeftResult.Ground.Contact.IsValid, rightHit = controller.RightResult.Ground.Contact.IsValid,
                weight = controller.LeftResult.Weight, minimumWeight, body = controller.BodyOffset.ToString("F3"),
                left = controller.LeftResult.Position.ToString("F3"), traces = controller.DebugRecorder.Traces.Count });
        }
        director.SetMode(1); await Task.Delay(1000);
        if (platformSteps != 0) throw new Exception("平台被动位移触发了脚步事件。");
        SceneView scene = SceneView.lastActiveSceneView;
        if (scene != null)
        {
            scene.drawGizmos = true;
            scene.LookAt(controller.transform.position + Vector3.up * 0.55f, Quaternion.Euler(15, -25, 0), 2.4f);
            scene.Repaint();
        }
        return new { modes = summaries, platformSteps };
    }
}
