using UnityEngine;

namespace IStepLearning
{
    /// <summary>物理检测替换点。测试可注入假查询；所有查询必须经过此边界。</summary>
    public interface IGroundProbe
    {
        /// <summary>执行查询并返回最近命中。输入中的输出字段被忽略。</summary>
        bool Cast(ProbeTrace query, ProbeSettings settings, out RaycastHit hit);
    }

    /// <summary>唯一直接调用 Physics 的模块，绘图记录不会引入额外物理查询。</summary>
    public sealed class GroundProbe : IGroundProbe
    {
        private readonly ProbeDebugRecorder _debug;
        /// <summary>累计实际查询数，可用于验证调试开关不改变查询次数。</summary>
        public int QueryCount { get; private set; }
        /// <summary>注入可选调试记录器。</summary>
        public GroundProbe(ProbeDebugRecorder debug = null) { _debug = debug; }

        /// <inheritdoc />
        public bool Cast(ProbeTrace query, ProbeSettings settings, out RaycastHit hit)
        {
            query.Direction = IkMath.Normal(query.Direction, Vector3.down);
            query.Distance = Mathf.Max(0, query.Distance);
            QueryCount++;
            bool found;
            switch (query.Shape)
            {
                case ProbeShape.Sphere:
                    found = Physics.SphereCast(query.Origin, Mathf.Max(0.001f, query.Radius), query.Direction,
                        out hit, query.Distance, settings.Layers, settings.Triggers);
                    break;
                case ProbeShape.Box:
                    found = Physics.BoxCast(query.Origin, query.HalfExtents, query.Direction,
                        out hit, query.Rotation, query.Distance, settings.Layers, settings.Triggers);
                    break;
                default:
                    found = Physics.Raycast(query.Origin, query.Direction, out hit, query.Distance,
                        settings.Layers, settings.Triggers);
                    break;
            }
#if UNITY_EDITOR
            if (_debug != null && _debug.Enabled)
            {
                query.HasHit = found;
                query.Hit = hit;
                _debug.Record(query);
            }
#endif
            return found;
        }

        /// <summary>整体接地检测。根位置位于脚底基准面，球扫跨越根上下各 distance 范围。</summary>
        public static GroundContact SampleBody(IGroundProbe probe, ProbeSettings settings, Vector3 root, Vector3 up)
        {
            float radius = Mathf.Max(0.001f, settings.GroundRadius);
            float distance = Mathf.Max(0.001f, settings.GroundDistance);
            var query = new ProbeTrace
            {
                Shape = ProbeShape.Sphere, Owner = ProbeOwner.Body, Label = "整体接地 SphereCast",
                Origin = root + up * (radius + distance), Direction = -up,
                Radius = radius, Distance = distance * 2, Rotation = Quaternion.identity
            };
            bool found = probe.Cast(query, settings, out RaycastHit hit);
            return new GroundContact(found, found ? hit.point : root,
                found ? IkMath.Normal(hit.normal, up) : up, found ? hit.transform : null);
        }
    }
}
