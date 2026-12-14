#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace IStepLearning
{
    /// <summary>仅编辑器编译的绘制器。只读取记录，不重新执行物理查询。</summary>
    public static class ProbeDebugDrawer
    {
        /// <summary>画出完整扫掠、命中形状、接触法线与求解目标。</summary>
        public static void Draw(ProbeDebugRecorder recorder, FootPose leftPose, FootPose rightPose,
            FootIkResult left, FootIkResult right)
        {
            if (!recorder.Enabled) return;
            Color oldColor = Gizmos.color;
            Matrix4x4 oldMatrix = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.identity;
            for (int i = 0; i < recorder.Traces.Count; i++)
            {
                ProbeTrace trace = recorder.Traces[i];
                Gizmos.color = OwnerColor(trace.Owner);
                Vector3 end = trace.Origin + trace.Direction * trace.Distance;
                Shape(trace, trace.Origin); Shape(trace, end);
                if (trace.Shape == ProbeShape.Box) ConnectBox(trace, end);
                else if (trace.Shape == ProbeShape.Sphere) ConnectSphere(trace, end);
                Arrow(trace.Origin, end, 0.06f);
                Gizmos.color = trace.HasHit ? Color.green : Color.red;
                if (trace.HasHit)
                {
                    Vector3 center = trace.Origin + trace.Direction * trace.Hit.distance;
                    Shape(trace, center); Cross(trace.Hit.point, 0.035f);
                    Gizmos.DrawLine(center, trace.Hit.point);
                    Arrow(trace.Hit.point, trace.Hit.point + trace.Hit.normal * 0.2f, 0.04f);
                }
                else Cross(end, 0.035f);
                // 世界空间只显示短编号，完整标签放到固定面板，避免五次检测挤在脚踝附近。
                Handles.Label(trace.Origin + Vector3.up * (i * 0.035f), $"#{i + 1}");
            }
            DrawFoot(leftPose, left, recorder.LeftCached);
            DrawFoot(rightPose, right, recorder.RightCached);
            DrawLegend(recorder);
            Gizmos.color = oldColor; Gizmos.matrix = oldMatrix;
        }
        /// <summary>固定屏幕图例列出每一次真实查询；不遮挡脚边的查询几何。</summary>
        private static void DrawLegend(ProbeDebugRecorder recorder)
        {
            Handles.BeginGUI();
            float width = SceneView.currentDrawingSceneView != null ? SceneView.currentDrawingSceneView.position.width : 500;
            // OnDrawGizmos 只有重绘阶段，不能使用依赖 Layout 阶段的 GUILayout。
            float panelWidth = Mathf.Max(200, Mathf.Min(430, width - 100));
            GUI.Box(new Rect(85, 70, panelWidth, 38 + recorder.Traces.Count * 22), GUIContent.none);
            GUI.Label(new Rect(93, 76, panelWidth - 16, 20), "本帧检测（青：左 / 橙：右 / 紫：身体）");
            for (int i = 0; i < recorder.Traces.Count; i++)
            {
                ProbeTrace trace = recorder.Traces[i];
                string owner = trace.Owner == ProbeOwner.LeftFoot ? "左脚" : trace.Owner == ProbeOwner.RightFoot ? "右脚" : "身体";
                GUI.Label(new Rect(93, 98 + i * 22, panelWidth - 16, 20),
                    $"#{i + 1} {owner} · {trace.Label} · {(trace.HasHit ? "命中" : "未命中")}");
            }
            Handles.EndGUI();
        }
        /// <summary>所属部位颜色不依赖命中状态。</summary>
        private static Color OwnerColor(ProbeOwner owner) => owner == ProbeOwner.LeftFoot ? Color.cyan :
            owner == ProbeOwner.RightFoot ? new Color(1, 0.55f, 0.1f) : new Color(0.8f, 0.3f, 1);
        /// <summary>在指定中心绘制查询形状，盒体使用真实旋转。</summary>
        private static void Shape(ProbeTrace trace, Vector3 center)
        {
            if (trace.Shape == ProbeShape.Sphere) Gizmos.DrawWireSphere(center, trace.Radius);
            else if (trace.Shape == ProbeShape.Box)
            {
                Matrix4x4 previous = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(center, trace.Rotation, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, trace.HalfExtents * 2);
                Gizmos.matrix = previous;
            }
            else Cross(center, 0.015f);
        }
        /// <summary>连接盒体的八个对应角点，表示完整扫掠体。</summary>
        private static void ConnectBox(ProbeTrace trace, Vector3 end)
        {
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = trace.Rotation * Vector3.Scale(trace.HalfExtents, new Vector3(x, y, z));
                        Gizmos.DrawLine(trace.Origin + corner, end + corner);
                    }
        }
        /// <summary>连接球扫截面的四条母线，与端点球体共同显示胶囊状范围。</summary>
        private static void ConnectSphere(ProbeTrace trace, Vector3 end)
        {
            Vector3 axis = Mathf.Abs(Vector3.Dot(trace.Direction, Vector3.up)) < 0.95f ? Vector3.up : Vector3.right;
            Vector3 a = Vector3.Cross(trace.Direction, axis).normalized * trace.Radius;
            Vector3 b = Vector3.Cross(trace.Direction, a).normalized * trace.Radius;
            Gizmos.DrawLine(trace.Origin + a, end + a); Gizmos.DrawLine(trace.Origin - a, end - a);
            Gizmos.DrawLine(trace.Origin + b, end + b); Gizmos.DrawLine(trace.Origin - b, end - b);
        }
        /// <summary>区分动画输入、脚目标和膝盖 Hint；缓存不伪造探测体。</summary>
        private static void DrawFoot(FootPose pose, FootIkResult result, bool cached)
        {
            Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(pose.Position, 0.025f);
            Gizmos.color = OwnerColor(result.Owner); Gizmos.DrawSphere(result.Position, 0.018f);
            Gizmos.DrawLine(pose.Position, result.Position); Cross(result.Knee, 0.035f);
            Gizmos.DrawLine(result.Position, result.Knee);
            Handles.Label(result.Position, cached ? "本帧复用缓存 / 最终脚目标" : "最终脚目标");
            if (cached && result.Ground.Contact.IsValid)
            {
                Cross(result.Ground.SurfacePoint, 0.025f);
                Arrow(result.Ground.SurfacePoint, result.Ground.SurfacePoint + result.Ground.Contact.Normal * 0.15f, 0.03f);
            }
        }
        /// <summary>绘制世界坐标十字标记。</summary>
        private static void Cross(Vector3 point, float radius)
        {
            Gizmos.DrawLine(point - Vector3.right * radius, point + Vector3.right * radius);
            Gizmos.DrawLine(point - Vector3.up * radius, point + Vector3.up * radius);
            Gizmos.DrawLine(point - Vector3.forward * radius, point + Vector3.forward * radius);
        }
        /// <summary>绘制带箭头的方向线，零长度时只保留线段。</summary>
        private static void Arrow(Vector3 start, Vector3 end, float size)
        {
            Gizmos.DrawLine(start, end);
            Vector3 direction = end - start;
            if (direction.sqrMagnitude < 0.000001f) return;
            Quaternion rotation = Quaternion.LookRotation(direction);
            Gizmos.DrawLine(end, end + rotation * new Vector3(size, 0, -size));
            Gizmos.DrawLine(end, end + rotation * new Vector3(-size, 0, -size));
        }
    }
}
#endif
