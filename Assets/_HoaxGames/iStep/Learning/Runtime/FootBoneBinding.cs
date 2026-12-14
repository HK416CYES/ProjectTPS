using UnityEngine;

namespace IStepLearning
{
    /// <summary>缓存一条腿的 Humanoid 骨骼；只有此适配对象读取 Animator 的单脚姿态。</summary>
    internal sealed class FootBoneBinding
    {
        internal readonly AvatarIKGoal Goal;
        internal readonly AvatarIKHint Hint;
        internal readonly ProbeOwner Owner;
        internal readonly FootMotionFilter Filter = new FootMotionFilter();
        internal readonly GroundMotionTracker Cache = new GroundMotionTracker();
        private readonly Transform _upper;
        private readonly Transform _lower;
        private readonly Transform _foot;
        private readonly Vector3 _upperAxis;
        private readonly Vector3 _lowerAxis;
        private readonly Vector3 _footAxis;
        internal bool IsValid => _upper != null && _lower != null && _foot != null;
        internal FootPose Pose;
        internal FootGround Ground;
        internal FootIkResult Result;

        /// <summary>建立左右侧映射并识别骨骼前向轴；不假设模型使用同一种骨骼轴约定。</summary>
        internal FootBoneBinding(Animator animator, bool left, Vector3 forward)
        {
            Goal = left ? AvatarIKGoal.LeftFoot : AvatarIKGoal.RightFoot;
            Hint = left ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee;
            Owner = left ? ProbeOwner.LeftFoot : ProbeOwner.RightFoot;
            _upper = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
            _lower = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
            _foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
            if (!IsValid) return;
            _upperAxis = KneeHintSolver.FindLocalForward(_upper, forward);
            _lowerAxis = KneeHintSolver.FindLocalForward(_lower, forward);
            _footAxis = KneeHintSolver.FindLocalForward(_foot, forward);
        }

        /// <summary>在任何身体或脚 IK 写入之前读取动画姿态。</summary>
        internal FootPose Read(Animator animator, KneeHintStrategy strategy)
        {
            Vector3 foot = animator.GetIKPosition(Goal);
            Vector3 knee = _lower.position;
            Vector3 bend = knee - foot;
            if (strategy == KneeHintStrategy.AnimationHint)
            {
                Vector3 hint = animator.GetIKHintPosition(Hint);
                if (IkMath.IsFinite(hint) && (hint - foot).sqrMagnitude > 0.000001f) bend = hint - foot;
            }
            else
            {
                bend = _upper.TransformDirection(_upperAxis) * Vector3.Distance(_upper.position, knee) +
                    _lower.TransformDirection(_lowerAxis) * Vector3.Distance(knee, foot);
                if (strategy == KneeHintStrategy.BonesAndFoot)
                    bend += _foot.TransformDirection(_footAxis) * Vector3.Distance(knee, foot);
            }
            Pose = new FootPose(foot, animator.GetIKRotation(Goal), _upper.position, knee, bend);
            return Pose;
        }
    }
}
