using UnityEngine;

namespace IStepLearning
{
    /// <summary>一只脚的探测缓存。平台移动、角色朝向或配置改变时立即失效。</summary>
    public sealed class GroundMotionTracker
    {
        private bool _hasSample;
        private Vector3 _foot;
        private Quaternion _rootRotation;
        private Transform _surface;
        private Transform _secondary;
        private Matrix4x4 _surfaceMatrix;
        private Matrix4x4 _secondaryMatrix;
        private int _configuration;
        /// <summary>上一轮地形结果，未命中也可缓存。</summary>
        public FootGround Ground { get; private set; }

        /// <summary>累计小位移相对于上一次真正探测判断，不是相对于上一帧。</summary>
        public bool NeedsSample(Vector3 foot, Quaternion rotation, float threshold, int configuration, bool force)
        {
            return force || !_hasSample || threshold <= 0 || configuration != _configuration ||
                (foot - _foot).sqrMagnitude > threshold * threshold ||
                Quaternion.Angle(rotation, _rootRotation) > 0.05f ||
                (_surface != null && _surface.localToWorldMatrix != _surfaceMatrix) ||
                (_secondary != null && _secondary.localToWorldMatrix != _secondaryMatrix) ||
                (Ground.Contact.IsValid && _surface == null);
        }
        /// <summary>保存本轮结果及命中平台姿态。</summary>
        public void Store(FootGround ground, Vector3 foot, Quaternion rotation, int configuration)
        {
            Ground = ground; _foot = foot; _rootRotation = rotation; _configuration = configuration;
            _surface = ground.Contact.Surface; _secondary = ground.SecondarySurface;
            _surfaceMatrix = _surface != null ? _surface.localToWorldMatrix : Matrix4x4.identity;
            _secondaryMatrix = _secondary != null ? _secondary.localToWorldMatrix : Matrix4x4.identity;
            _hasSample = true;
        }
        /// <summary>重置后下一轮必定探测。</summary>
        public void Reset() { _hasSample = false; Ground = default; }
        /// <summary>从世界位移扣除平台被动位移，返回角色主动运动速度。</summary>
        public static Vector3 RelativeVelocity(Vector3 current, Vector3 previous, Vector3 platformDelta, float dt) =>
            dt > 0 ? (current - previous - platformDelta) / dt : Vector3.zero;
        /// <summary>计算影响探测的参数签名；数值调整会使缓存失效，无需分配数组。</summary>
        public static int ConfigurationKey(ProbeSettings s, float range, bool movingDown)
        {
            unchecked
            {
                int hash = s.Layers.value;
                hash = hash * 31 + s.FootHeight.GetHashCode(); hash = hash * 31 + s.FootLength.GetHashCode();
                hash = hash * 31 + s.FootWidth.GetHashCode(); hash = hash * 31 + s.ForwardBias.GetHashCode();
                hash = hash * 31 + s.MaxStepUp.GetHashCode(); hash = hash * 31 + s.CastMargin.GetHashCode();
                hash = hash * 31 + s.MaxGroundAngle.GetHashCode(); hash = hash * 31 + s.MaxGeometryAngle.GetHashCode();
                hash = hash * 31 + s.AutomaticFootHeight.GetHashCode(); hash = hash * 31 + (int)s.Triggers;
                return hash * 31 + range.GetHashCode() + (movingDown ? 1 : 0);
            }
        }
    }
}
