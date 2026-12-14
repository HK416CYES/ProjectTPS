using UnityEngine;

namespace IStepLearning
{
    /// <summary>一只脚的平滑状态。保存偏移而非绝对位置，使角色移动时不会拖着旧世界坐标。</summary>
    public sealed class FootMotionFilter
    {
        private Vector3 _offset;
        private Vector3 _velocity;
        private Quaternion _rotation = Quaternion.identity;
        /// <summary>当前平滑位置偏移。</summary>
        public Vector3 Offset => _offset;
        /// <summary>当前相对动画的脚踝旋转。</summary>
        public Quaternion Rotation => _rotation;

        /// <summary>更新脚部位置，外推仅响应目标变化；限制下降过冲。</summary>
        public Vector3 UpdatePosition(Vector3 desired, Vector3 up, float verticalSpeed, float bodyDelta,
            bool hasGround, MotionSettings settings, float dt)
        {
            if (dt <= 0) return _offset;
            Vector3 difference = desired - _offset;
            Vector3 extrapolation = Vector3.zero;
            if (hasGround && difference.magnitude > 0.01f)
            {
                if (Vector3.Dot(difference, up) > 0)
                    extrapolation = difference * Mathf.Max(0, verticalSpeed >= 0
                        ? settings.UpwardExtrapolation : settings.DownwardExtrapolation);
                else if (verticalSpeed > 0.01f)
                    extrapolation = difference * Mathf.Abs(bodyDelta) * Mathf.Max(0, settings.PullDownExtrapolation);
            }
            Vector3 target = desired + extrapolation;
            if (settings.Interpolation == PositionInterpolation.SmoothDamp)
                _offset = Vector3.SmoothDamp(_offset, target, ref _velocity,
                    1 / Mathf.Max(0.01f, settings.PositionStiffness), Mathf.Infinity, dt);
            else _offset = Vector3.Lerp(_offset, target, IkMath.Blend(settings.PositionStiffness, dt));
            if (bodyDelta < 0 && settings.AntiIntersectionStiffness > 0 &&
                Vector3.Dot(_offset - desired, up) < 0)
                _offset = Vector3.Lerp(_offset, desired, IkMath.Blend(settings.AntiIntersectionStiffness, dt));
            return _offset;
        }

        /// <summary>判断是否接近贴地。零目标偏移使用绝对高度，避免 0/0。</summary>
        public bool IsNearGround(Vector3 position, Vector3 desiredOffset, FootGround ground,
            Vector3 up, MotionSettings settings)
        {
            if (!ground.Contact.IsValid) return false;
            float gap = Mathf.Abs(Vector3.Dot(position - ground.GluedPosition, up));
            if (gap <= Mathf.Max(0, settings.ContactDistance)) return true;
            float size = desiredOffset.magnitude;
            // 偏移完成度只有在目标本身接近接地时才有意义，抬脚阶段不能因此强制贴坡。
            float targetGap = Mathf.Abs(Vector3.Dot(position - _offset + desiredOffset - ground.GluedPosition, up));
            return targetGap <= settings.ContactDistance && size > 0.0001f &&
                _offset.magnitude / size >= settings.ContactProgress;
        }

        /// <summary>计算从角色 up 到地面法线的增量旋转，再与动画旋转相乘。</summary>
        public Quaternion UpdateRotation(Vector3 normal, Vector3 up, bool adapt, MotionSettings settings, float dt)
        {
            Quaternion target = Quaternion.identity;
            if (adapt)
            {
                normal = IkMath.Normal(normal, up);
                Vector3 axis = Vector3.Cross(up, normal);
                float angle = Mathf.Min(Vector3.Angle(up, normal), Mathf.Clamp(settings.MaxAnkleAngle, 0, 89));
                if (axis.sqrMagnitude > 0.000001f) target = Quaternion.AngleAxis(angle, axis.normalized);
            }
            _rotation = Quaternion.Slerp(_rotation, target, IkMath.Blend(settings.RotationStiffness, dt));
            return _rotation;
        }
        /// <summary>清理偏移、速度和旋转，防止重新启用时使用旧平台的位置。</summary>
        public void Reset() { _offset = _velocity = Vector3.zero; _rotation = Quaternion.identity; }
    }
}
