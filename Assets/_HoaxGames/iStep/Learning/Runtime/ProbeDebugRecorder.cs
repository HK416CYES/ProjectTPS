using System.Collections.Generic;
using UnityEngine;

namespace IStepLearning
{
    /// <summary>物理查询形状，记录完整扫掠而不额外查询场景。</summary>
    public enum ProbeShape { Ray, Sphere, Box }

    /// <summary>一次真实物理查询的输入及输出，用于重现该查询。</summary>
    public struct ProbeTrace
    {
        /// <summary>检测的形状、部位和名称。</summary>
        public ProbeShape Shape;
        /// <summary>所属脚或身体。</summary>
        public ProbeOwner Owner;
        /// <summary>静态标签，无需在运行时拼接字符串。</summary>
        public string Label;
        /// <summary>扫掠起点，射线起点或形状中心。</summary>
        public Vector3 Origin;
        /// <summary>世界单位方向。</summary>
        public Vector3 Direction;
        /// <summary>最大扫掠距离。</summary>
        public float Distance;
        /// <summary>球半径。</summary>
        public float Radius;
        /// <summary>盒子的半尺寸。</summary>
        public Vector3 HalfExtents;
        /// <summary>盒子的世界旋转。</summary>
        public Quaternion Rotation;
        /// <summary>物理查询是否命中；几何过滤可能随后拒绝此命中。</summary>
        public bool HasHit;
        /// <summary>物理命中快照，distance 是扫掠中心移动距离。</summary>
        public RaycastHit Hit;
    }

    /// <summary>同一帧追加记录；下一帧替换。暂停时最后一帧数据仍可观察。</summary>
    public sealed class ProbeDebugRecorder
    {
        private readonly List<ProbeTrace> _traces = new List<ProbeTrace>(16);
        private int _frame = -1;
        /// <summary>当前是否允许记录；播放器中始终关闭。</summary>
        public bool Enabled { get; private set; }
        /// <summary>最后一帧的所有实际查询。</summary>
        public IReadOnlyList<ProbeTrace> Traces => _traces;
        /// <summary>左脚是否复用了缓存。</summary>
        public bool LeftCached { get; private set; }
        /// <summary>右脚是否复用了缓存。</summary>
        public bool RightCached { get; private set; }

        /// <summary>开始一次回调；同帧多次回调不会清空前面的查询。</summary>
        public void BeginFrame(int frame, bool enabled)
        {
#if UNITY_EDITOR
            Enabled = enabled;
#else
            Enabled = false;
#endif
            if (!Enabled) { Clear(); return; }
            if (_frame == frame) return;
            _traces.Clear();
            LeftCached = RightCached = false;
            _frame = frame;
        }

        /// <summary>仅在开启调试时追加查询，集合容量会复用。</summary>
        public void Record(ProbeTrace trace) { if (Enabled) _traces.Add(trace); }
        /// <summary>缓存复用不产生假查询，只记录状态。</summary>
        public void MarkCached(ProbeOwner owner)
        {
            if (!Enabled) return;
            if (owner == ProbeOwner.LeftFoot) LeftCached = true;
            if (owner == ProbeOwner.RightFoot) RightCached = true;
        }
        /// <summary>关闭或重置时清除所有可视化数据。</summary>
        public void Clear()
        { _traces.Clear(); _frame = -1; LeftCached = RightCached = false; Enabled = false; }
    }
}
