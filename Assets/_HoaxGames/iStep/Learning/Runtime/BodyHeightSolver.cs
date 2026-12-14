using UnityEngine;

namespace IStepLearning
{
    /// <summary>双脚支撑高度协调结果；下降量分别保留，防止低脚把高脚也拉入地面。</summary>
    public readonly struct BodyTargets
    {
        /// <summary>身体沿 up 的有符号目标高度。</summary>
        public readonly float Height;
        /// <summary>左脚额外下降量，非正值。</summary>
        public readonly float LeftDown;
        /// <summary>右脚额外下降量，非正值。</summary>
        public readonly float RightDown;
        /// <summary>构造身体和双脚协同目标。</summary>
        public BodyTargets(float height, float leftDown, float rightDown)
        { Height = height; LeftDown = leftDown; RightDown = rightDown; }
    }

    /// <summary>身体只沿角色 up 升降，维护独立平滑状态，不改变根 Transform。</summary>
    public sealed class BodyHeightSolver
    {
        private float _height;
        private float _velocity;
        private float _crouch;
        /// <summary>尚未乘权重的平滑身体高度。</summary>
        public float Height => _height;

        /// <summary>有低脚时取最低支撑面；两脚均在高处时取较低的高面。</summary>
        /// <remarks>悬空脚采用另一低脚的高度作为下降参考，但不伪造接触结果。</remarks>
        public static BodyTargets Solve(FootGround left, FootGround right, Vector3 root, Vector3 up,
            float maxCorrection, bool allowRise)
        {
            float limit = Mathf.Max(0.001f, maxCorrection);
            float l = left.Contact.IsValid ? Vector3.Dot(left.SurfacePoint - root, up) : 0;
            float r = right.Contact.IsValid ? Vector3.Dot(right.SurfacePoint - root, up) : 0;
            if (!left.Contact.IsValid && r < 0) l = r;
            if (!right.Contact.IsValid && l < 0) r = l;
            if (Mathf.Abs(l - r) > limit)
            {
                // 太大的落差不能由人体腿长合理吸收，忽略过低一侧对身体的拖拽。
                if (l < r) l = 0; else r = 0;
            }
            l = Mathf.Clamp(l, -limit, limit);
            r = Mathf.Clamp(r, -limit, limit);
            float target = Mathf.Min(l, r);
            if (!allowRise) target = Mathf.Min(0, target);
            return new BodyTargets(target, Mathf.Min(0, l), Mathf.Min(0, r));
        }

        /// <summary>更新身体平滑，零时间步保持当前值。</summary>
        public float Update(float target, BodySettings settings, float dt)
        {
            if (dt <= 0) return _height;
            if (settings.Interpolation == PositionInterpolation.SmoothDamp)
                _height = Mathf.SmoothDamp(_height, target, ref _velocity,
                    1 / Mathf.Max(0.01f, settings.Stiffness), Mathf.Infinity, dt);
            else _height = Mathf.Lerp(_height, target, IkMath.Blend(settings.Stiffness, dt));
            return _height;
        }

        /// <summary>蹲姿补偿使抬高脚部时身体不会过分压低；不包含身体倾斜。</summary>
        public float UpdateCrouch(bool crouching, float leftRaise, float rightRaise, BodySettings settings, float dt)
        {
            float desired = crouching ? (Mathf.Max(0, Mathf.Max(leftRaise, rightRaise)) - _height)
                * (1 - Mathf.Clamp01(settings.CrouchTolerance)) : 0;
            _crouch = Mathf.Lerp(_crouch, desired, IkMath.Blend(settings.Stiffness, dt));
            return _crouch;
        }
        /// <summary>角色传送、禁用或重新初始化时清除历史高度。</summary>
        public void Reset() { _height = _velocity = _crouch = 0; }
    }
}
