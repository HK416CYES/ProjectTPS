using System;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using IStepLearning;

/// <summary>固定示例姿态并验证暂停绘图不会触发新物理查询。</summary>
public static class CaptureIStepLearningState
{
    /// <summary>准备完整检测帧，暂停后确认记录保留、查询计数不增长。</summary>
    public static async Task<object> Prepare()
    {
        Application.runInBackground = true;
        EditorApplication.isPaused = false;
        var director = UnityEngine.Object.FindFirstObjectByType<FootIkDemoDirector>();
        director.AutoCycle = false; director.SetMode(1);
        var controller = director.Learning;
        controller.ShowDetectionDebug = true; controller.Settings.Probe.MovementThreshold = 0;
        await Task.Delay(1200);
        EditorApplication.isPaused = true;
        // 暂停请求在帧边界生效，先等待正在执行的动画回调结束，再建立计数基线。
        await Task.Delay(200);
        int count = controller.QueryCount;
        var scene = EditorWindow.GetWindow<SceneView>();
        scene.drawGizmos = true;
        scene.LookAtDirect(controller.transform.position + Vector3.up * 0.45f, Quaternion.Euler(20, -25, 0), 1.6f);
        scene.Repaint();
        await Task.Delay(300);
        if (count != controller.QueryCount) throw new Exception("暂停绘图引发了额外查询。");
        if (controller.DebugRecorder.Traces.Count != 5) throw new Exception("缺少完整查询记录。");
        return new { paused = true, records = controller.DebugRecorder.Traces.Count, queriesUnchanged = true };
    }

    /// <summary>截图后测试关闭和禁用立即清理，然后恢复临时运行设置。</summary>
    public static async Task<object> Finish()
    {
        var controller = UnityEngine.Object.FindFirstObjectByType<FootIkController>();
        controller.ShowDetectionDebug = false;
        if (controller.DebugRecorder.Traces.Count != 0) throw new Exception("关闭开关未清理记录。");
        controller.ShowDetectionDebug = true;
        EditorApplication.isPaused = false;
        await Task.Delay(200);
        controller.enabled = false;
        if (controller.DebugRecorder.Traces.Count != 0) throw new Exception("禁用组件未清理记录。");
        Application.runInBackground = false;
        var scene = SceneView.lastActiveSceneView;
        if (scene != null) scene.maximized = SessionState.GetBool("IStepLearning.SceneMaximized", false);
        return new { toggleClears = true, disableClears = true };
    }
}
