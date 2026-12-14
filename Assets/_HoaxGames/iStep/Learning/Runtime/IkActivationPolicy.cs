using UnityEngine;

namespace IStepLearning
{
    /// <summary>隔离动画状态判断与权重渐变，使几何求解器不依赖 Animator 状态机。</summary>
    public sealed class IkActivationPolicy
    {
        private readonly AnimationStateRule[] _disabled;
        private readonly AnimationStateRule[] _crouching;
        private readonly int[] _disabledHashes;
        private readonly int[] _crouchHashes;
        /// <summary>当前渐变系数；与用户权重相乘后输出。</summary>
        public float Blend { get; private set; }

        /// <summary>初始化时缓存状态哈希，修改配置后调用 Controller.ResetState 重建。</summary>
        public IkActivationPolicy(FootIkSettings settings)
        {
            _disabled = settings.DisabledStates ?? System.Array.Empty<AnimationStateRule>();
            _crouching = settings.CrouchingStates ?? System.Array.Empty<AnimationStateRule>();
            _disabledHashes = Hash(_disabled); _crouchHashes = Hash(_crouching);
        }
        /// <summary>综合接地、动画和上升速度；ForceValid 跳过这些限制。</summary>
        public bool IsActive(Animator animator, GroundContact contact, IkValidity validity,
            float upwardSpeed, float threshold)
        {
            if (validity == IkValidity.ForceInvalid) return false;
            if (validity == IkValidity.ForceValid) return true;
            return contact.IsValid && !(threshold > 0 && upwardSpeed > threshold) &&
                !Matches(animator, _disabled, _disabledHashes);
        }
        /// <summary>查询蹲姿动画状态，外部蹲姿开关由 Controller 合并。</summary>
        public bool IsCrouching(Animator animator) => Matches(animator, _crouching, _crouchHashes);
        /// <summary>按每秒变化速率渐变，最终精确到达 0 或 1。</summary>
        public float Update(bool active, float speed, float dt)
        { Blend = Mathf.MoveTowards(Blend, active ? 1 : 0, Mathf.Max(0.01f, speed) * Mathf.Max(0, dt)); return Blend; }

        /// <summary>转换规则名称；空规则不会匹配任何动画。</summary>
        private static int[] Hash(AnimationStateRule[] rules)
        {
            var hashes = new int[rules.Length];
            for (int i = 0; i < rules.Length; i++) hashes[i] = rules[i] == null || string.IsNullOrWhiteSpace(rules[i].StateName)
                ? 0 : Animator.StringToHash(rules[i].StateName);
            return hashes;
        }
        /// <summary>过渡期间按目标状态判断，避免离开禁用动画时仍被旧状态阻止。</summary>
        private static bool Matches(Animator animator, AnimationStateRule[] rules, int[] hashes)
        {
            for (int i = 0; i < rules.Length; i++)
            {
                var rule = rules[i];
                if (rule == null || hashes[i] == 0 || rule.Layer < 0 || rule.Layer >= animator.layerCount) continue;
                var state = animator.IsInTransition(rule.Layer) ? animator.GetNextAnimatorStateInfo(rule.Layer)
                    : animator.GetCurrentAnimatorStateInfo(rule.Layer);
                if (state.shortNameHash == hashes[i]) return true;
            }
            return false;
        }
    }
}
