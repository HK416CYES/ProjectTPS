using UnityEngine;

namespace IStepLearning
{
    /// <summary>通过两段腿长和弯曲平面计算膝盖 Hint；骨骼最终旋转由 Animator 求解。</summary>
    public static class KneeHintSolver
    {
        /// <summary>求解三角形第三顶点，所有位置均为世界坐标。</summary>
        /// <param name="pose">原动画的髋、膝、脚及弯曲方向。</param>
        /// <param name="newHip">应用身体偏移后的髋位置。</param>
        /// <param name="newFoot">平滑后的脚目标。</param>
        /// <returns>有限的膝盖位置，即使腿长或髋脚距离退化也不会返回 NaN。</returns>
        public static Vector3 Solve(FootPose pose, Vector3 newHip, Vector3 newFoot)
        {
            float a = Vector3.Distance(pose.Hip, pose.Knee);
            float b = Vector3.Distance(pose.Knee, pose.Position);
            Vector3 axis = newHip - newFoot;
            float distance = axis.magnitude;
            if (a < 0.0001f || b < 0.0001f || distance < 0.0001f)
                return (newHip + newFoot) * 0.5f;
            Vector3 direction = axis / distance;
            // 夹紧三角形可行区间后再求 acos；避免直腿和目标超出腿长导致 NaN。
            float c = Mathf.Clamp(distance, Mathf.Abs(a - b) + 0.00001f, a + b - 0.00001f);
            float cosine = Mathf.Clamp((b * b + c * c - a * a) / (2 * b * c), -1, 1);
            float x = cosine * b;
            float y = Mathf.Sqrt(Mathf.Max(0, 1 - cosine * cosine)) * b;
            Vector3 originalAxis = IkMath.Normal(pose.Hip - pose.Position, direction);
            Vector3 bend = Quaternion.FromToRotation(originalAxis, direction) * pose.BendDirection;
            bend = Vector3.ProjectOnPlane(bend, direction);
            if (bend.sqrMagnitude < 0.000001f)
            {
                Vector3 fallback = Mathf.Abs(Vector3.Dot(direction, Vector3.forward)) < 0.95f
                    ? Vector3.forward : Vector3.right;
                bend = Vector3.ProjectOnPlane(fallback, direction);
            }
            return newFoot + direction * x + bend.normalized * y;
        }

        /// <summary>从骨骼的三个局部轴中找出最接近角色前方的轴，保存为骨骼局部方向。</summary>
        public static Vector3 FindLocalForward(Transform bone, Vector3 characterForward)
        {
            Vector3 local = bone.InverseTransformDirection(characterForward);
            Vector3 absolute = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
            if (absolute.x >= absolute.y && absolute.x >= absolute.z) return Vector3.right * Mathf.Sign(local.x);
            return absolute.y >= absolute.z ? Vector3.up * Mathf.Sign(local.y) : Vector3.forward * Mathf.Sign(local.z);
        }
    }
}
