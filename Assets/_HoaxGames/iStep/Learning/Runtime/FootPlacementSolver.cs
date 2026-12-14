using UnityEngine;

namespace IStepLearning
{
    /// <summary>
    /// 单脚坡面几何。基于 iStep 的脚掌盒扫与辅助球扫，分开保存贴地位置和动画目标。
    /// 不持有 Animator，也不处理平滑，因此可直接测试检测和几何关系。
    /// </summary>
    public sealed class FootPlacementSolver
    {
        private readonly IGroundProbe _probe;
        /// <summary>构造求解器，左右脚可共享同一个无状态实例。</summary>
        public FootPlacementSolver(IGroundProbe probe) { _probe = probe; }

        /// <summary>在角色脚底基准面投影动画脚位置，再探测脚掌下方地形。</summary>
        /// <param name="pose">本帧未修正的动画姿态。</param>
        /// <param name="root">角色根世界位置。</param>
        /// <param name="rotation">角色根旋转，不是脚踝旋转。</param>
        /// <param name="settings">检测参数。</param>
        /// <param name="downRange">当前允许的向下检测范围。</param>
        /// <param name="movingDown">是否主动向下运动，已扣除平台位移。</param>
        /// <param name="owner">左脚或右脚。</param>
        /// <returns>包含接触点、法线和最低脚目标的值结果。</returns>
        public FootGround Sample(FootPose pose, Vector3 root, Quaternion rotation, ProbeSettings settings,
            float downRange, bool movingDown, ProbeOwner owner)
        {
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;
            Vector3 bottom = pose.Position - Vector3.Project(pose.Position - root, up);
            float height = Mathf.Max(0.001f, settings.FootHeight);
            float length = Mathf.Max(0.001f, settings.FootLength);
            if (movingDown)
            {
                Vector3 footForward = pose.Rotation * Vector3.forward;
                height += Mathf.Max(0, -Vector3.Dot(footForward, up)) *
                    (settings.ForwardBias + length * 0.5f) * Mathf.Clamp01(settings.AutomaticFootHeight);
                length = Mathf.Max(height, Mathf.Abs(Vector3.Dot(footForward, forward)) * length);
            }
            float halfHeight = Mathf.Max(height * 0.01f, 0.01f);
            float stepUp = Mathf.Max(0.001f, settings.MaxStepUp);
            float margin = Mathf.Max(0, settings.CastMargin);
            Vector3 baseOrigin = bottom + up * (stepUp + halfHeight + margin);
            var query = new ProbeTrace
            {
                Shape = ProbeShape.Box, Owner = owner, Label = "脚掌 BoxCast",
                Origin = baseOrigin + forward * settings.ForwardBias, Direction = -up,
                Distance = stepUp + Mathf.Max(0, downRange) + margin,
                HalfExtents = new Vector3(Mathf.Max(0.001f, settings.FootWidth) * 0.5f, halfHeight, length * 0.5f),
                Rotation = rotation
            };
            if (!_probe.Cast(query, settings, out RaycastHit boxHit))
                return Miss(pose.Position, bottom, up);

            Vector3 normal = IkMath.Normal(boxHit.normal, up);
            float angle = Vector3.Angle(up, normal);
            Vector3 foundBottom = baseOrigin - up * (boxHit.distance + halfHeight);
            Vector3 original = foundBottom + up * height;
            var sphere = new ProbeTrace
            {
                Shape = ProbeShape.Sphere, Owner = owner, Label = "坡面修正 SphereCast",
                Origin = baseOrigin + up * height, Direction = -up, Radius = height,
                Distance = query.Distance, Rotation = Quaternion.identity
            };
            bool sphereFound = _probe.Cast(sphere, settings, out RaycastHit sphereHit);
            if (sphereFound)
            {
                Vector3 sphereNormal = IkMath.Normal(sphereHit.normal, up);
                float sphereAngle = Vector3.Angle(up, sphereNormal);
                Vector3 connection = sphereHit.point - boxHit.point;
                if (Mathf.Abs(sphereAngle - angle) > 1 && connection.sqrMagnitude > 0.000001f)
                {
                    Vector3 right = Vector3.Cross(connection.normalized, up);
                    Vector3 candidate = IkMath.Normal(Vector3.Cross(right, connection.normalized), up);
                    float candidateAngle = Vector3.Angle(up, candidate);
                    if (candidateAngle < angle)
                    {
                        normal = candidate; angle = candidateAngle;
                        if (sphereAngle > angle) { normal = sphereNormal; angle = sphereAngle; }
                    }
                }
            }
            if (angle > Mathf.Clamp(settings.MaxGroundAngle, 0, 89)) return Miss(pose.Position, bottom, up);

            // 斜面上的脚掌厚度沿 up 轴为 h / cos(alpha)，而非简单的 h。
            float cosine = Mathf.Max(0.05f, Mathf.Cos(Mathf.Min(angle,
                Mathf.Clamp(settings.MaxGeometryAngle, 0, 85)) * Mathf.Deg2Rad));
            Vector3 difference = foundBottom - boxHit.point;
            Vector3 tangent = Vector3.Cross(normal, Vector3.Cross(difference.normalized, normal)).normalized;
            foundBottom += Vector3.Project(tangent * (difference.magnitude / cosine), up);
            Vector3 glued = foundBottom + up * (height / cosine);
            if (sphereFound && Vector3.Dot(glued - original, up) > 0)
            {
                Vector3 sphereCenter = sphere.Origin - up * sphereHit.distance;
                if (Vector3.Dot(sphereCenter - glued, up) < 0) glued = sphereCenter;
            }
            float elevation = Vector3.Dot(glued - bottom, up);
            glued -= up * Mathf.Max(0, elevation - stepUp - height);
            Vector3 surfacePoint = glued - up * height;
            if (!IkMath.IsFinite(glued)) return Miss(pose.Position, bottom, up);
            return new FootGround(new GroundContact(true, boxHit.point, normal, boxHit.transform),
                glued, surfacePoint, sphereFound ? sphereHit.transform : null);
        }

        /// <summary>先保留动画抬脚，再加入每脚下降量；最终不能低于贴地位置。</summary>
        public static Vector3 Target(FootPose pose, FootGround ground, float downwardOffset, Vector3 up)
        {
            if (!ground.Contact.IsValid) return pose.Position + up * downwardOffset;
            float raise = Mathf.Max(0, Vector3.Dot(ground.GluedPosition - pose.Position, up));
            Vector3 target = pose.Position + up * (raise + downwardOffset);
            float below = Vector3.Dot(ground.GluedPosition - target, up);
            return target + up * Mathf.Max(0, below);
        }

        /// <summary>未命中时保留动画位置，不沿用上一块地面的旋转。</summary>
        private static FootGround Miss(Vector3 position, Vector3 bottom, Vector3 up) =>
            new FootGround(new GroundContact(false, bottom, up, null), position, bottom);
    }
}
