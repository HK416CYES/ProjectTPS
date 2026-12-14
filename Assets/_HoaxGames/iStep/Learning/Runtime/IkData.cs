using UnityEngine;

namespace IStepLearning
{
    /// <summary>探测所属部位；用于状态索引和调试颜色。</summary>
    public enum ProbeOwner { Body, LeftFoot, RightFoot }

    /// <summary>一次物理接触的值快照。Point 是接触点，不是扫掠形状的中心。</summary>
    public readonly struct GroundContact
    {
        /// <summary>命中是否有效。</summary>
        public readonly bool IsValid;
        /// <summary>接触点的世界坐标。</summary>
        public readonly Vector3 Point;
        /// <summary>单位世界法线。</summary>
        public readonly Vector3 Normal;
        /// <summary>主命中的物体，用于特效与平台识别。</summary>
        public readonly Transform Surface;
        /// <summary>构造一个独立的接触快照。</summary>
        public GroundContact(bool valid, Vector3 point, Vector3 normal, Transform surface)
        { IsValid = valid; Point = point; Normal = normal; Surface = surface; }
    }

    /// <summary>单脚地形结果；动画抬脚目标与地面最低允许位置分开保存。</summary>
    public readonly struct FootGround
    {
        /// <summary>主检测接触快照。</summary>
        public readonly GroundContact Contact;
        /// <summary>辅助球扫命中对象。</summary>
        public readonly Transform SecondarySurface;
        /// <summary>脚贴地时 IK 点应处于的位置。</summary>
        public readonly Vector3 GluedPosition;
        /// <summary>用于身体高度计算的地面参考点。</summary>
        public readonly Vector3 SurfacePoint;
        /// <summary>构造地形结果。</summary>
        public FootGround(GroundContact contact, Vector3 glued, Vector3 surfacePoint, Transform secondary = null)
        { Contact = contact; GluedPosition = glued; SurfacePoint = surfacePoint; SecondarySurface = secondary; }
    }

    /// <summary>求解前读取的动画单脚姿态，所有位置都在世界空间。</summary>
    public readonly struct FootPose
    {
        /// <summary>原动画脚 IK 位置。</summary>
        public readonly Vector3 Position;
        /// <summary>原动画脚旋转。</summary>
        public readonly Quaternion Rotation;
        /// <summary>原动画髋部腿骨起点。</summary>
        public readonly Vector3 Hip;
        /// <summary>原动画膝盖位置。</summary>
        public readonly Vector3 Knee;
        /// <summary>用于 Hint 的弯曲方向，长度不参与最终计算。</summary>
        public readonly Vector3 BendDirection;
        /// <summary>构造一份动画姿态快照。</summary>
        public FootPose(Vector3 position, Quaternion rotation, Vector3 hip, Vector3 knee, Vector3 bend)
        { Position = position; Rotation = rotation; Hip = hip; Knee = knee; BendDirection = bend; }
    }

    /// <summary>发布给外部和调试器的单脚求解结果，不暴露内部可变状态。</summary>
    public readonly struct FootIkResult
    {
        /// <summary>脚所属侧。</summary>
        public readonly ProbeOwner Owner;
        /// <summary>最终 IK 目标世界位置。</summary>
        public readonly Vector3 Position;
        /// <summary>最终 IK 目标世界旋转。</summary>
        public readonly Quaternion Rotation;
        /// <summary>最终膝盖 Hint 世界位置。</summary>
        public readonly Vector3 Knee;
        /// <summary>用于本轮求解的地形结果。</summary>
        public readonly FootGround Ground;
        /// <summary>是否接近地面；不是物理碰撞回调。</summary>
        public readonly bool IsNearGround;
        /// <summary>此结果的权重。</summary>
        public readonly float Weight;
        /// <summary>创建可安全延迟消费的值快照。</summary>
        public FootIkResult(ProbeOwner owner, Vector3 position, Quaternion rotation, Vector3 knee,
            FootGround ground, bool nearGround, float weight)
        { Owner = owner; Position = position; Rotation = rotation; Knee = knee;
          Ground = ground; IsNearGround = nearGround; Weight = weight; }
    }

    /// <summary>共用的数值安全操作，不依赖 Animator 或物理场景。</summary>
    public static class IkMath
    {
        /// <summary>判断向量所有分量是否为有限数。</summary>
        public static bool IsFinite(Vector3 value) => IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
        /// <summary>判断标量是否为有限数。</summary>
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        /// <summary>返回单位方向；退化输入使用备用方向。</summary>
        public static Vector3 Normal(Vector3 value, Vector3 fallback) =>
            IsFinite(value) && value.sqrMagnitude > 0.000001f ? value.normalized : fallback;
        /// <summary>与帧率关系较小的指数插值系数；零时间步保持不变。</summary>
        public static float Blend(float speed, float dt) => 1 - Mathf.Exp(-Mathf.Max(0.01f, speed) * Mathf.Max(0, dt));
        /// <summary>取向上方向的有符号距离，正值向上。</summary>
        public static float Height(Vector3 delta, Vector3 up) => Vector3.Dot(delta, up);
    }
}
