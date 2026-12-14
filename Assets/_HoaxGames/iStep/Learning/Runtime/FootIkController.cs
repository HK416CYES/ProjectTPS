using System;
using UnityEngine;

namespace IStepLearning
{
    /// <summary>
    /// 教学版入口：只负责生命周期、模块调度和 Animator 输入输出。
    /// 几何检测、身体补偿、平滑、膝盖与事件分别在独立类中实现。
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    [AddComponentMenu("iStep Learning/Foot IK Controller")]
    public sealed class FootIkController : MonoBehaviour
    {
        [SerializeField, Tooltip("脚部 IK 的分组参数。距离使用世界单位，默认角色缩放为 1。")]
        private FootIkSettings _settings = new FootIkSettings();
        [SerializeField, InspectorName("显示检测调试"), Tooltip("运行后在 Scene 窗口开启 Gizmos，可看到每次真实检测、命中和目标。无需选中角色；暂停后保留最后一帧。")]
        private bool _showDetectionDebug;
        [SerializeField, Tooltip("外部指定的有效性模式。ForceInvalid 会渐退，不停止接地检测。")]
        private IkValidity _validity;
        [SerializeField, Tooltip("外部蹲姿开关，与配置中的蹲姿动画状态取或。")]
        private bool _isCrouching;
        private Animator _animator;
        private FootBoneBinding _left;
        private FootBoneBinding _right;
        private readonly BodyHeightSolver _body = new BodyHeightSolver();
        private readonly FootstepTracker _steps = new FootstepTracker();
        private readonly ProbeDebugRecorder _debug = new ProbeDebugRecorder();
        private GroundProbe _probe;
        private FootPlacementSolver _placement;
        private IkActivationPolicy _activation;
        private Vector3 _previousRoot;
        private float _previousBodyHeight;
        private Vector3 _platformDelta;
        private bool _ready;
        private bool _wasActive;
        private GroundContact _lastGround;
        private int _motionFrame = -1;
        private Vector3 _frameVelocity;
        private Vector3 _framePlatformDelta;

        /// <summary>可配置参数；修改动画状态数组后需要 ResetState 重建哈希。</summary>
        public FootIkSettings Settings => _settings;
        /// <summary>脚 IK 的总权重，限制在 0 到 1。</summary>
        public float Weight { get => _settings.Weight; set => _settings.Weight = Mathf.Clamp01(value); }
        /// <summary>身体高度补偿权重。</summary>
        public float BodyWeight { get => _settings.Body.Weight; set => _settings.Body.Weight = Mathf.Clamp01(value); }
        /// <summary>是否由外部强制启用蹲姿补偿。</summary>
        public bool IsCrouching { get => _isCrouching; set => _isCrouching = value; }
        /// <summary>脚 IK 有效性控制。</summary>
        public IkValidity Validity { get => _validity; set => _validity = value; }
        /// <summary>调试开关，关闭时立刻清理查询记录。</summary>
        public bool ShowDetectionDebug
        { get => _showDetectionDebug; set { _showDetectionDebug = value; if (!value) _debug.Clear(); } }
        /// <summary>最近一次整体接地检测结果，不等于动画允许 IK 工作。</summary>
        public GroundContact Ground { get; private set; }
        /// <summary>左脚结果值快照。</summary>
        public FootIkResult LeftResult => _left != null ? _left.Result : default;
        /// <summary>右脚结果值快照。</summary>
        public FootIkResult RightResult => _right != null ? _right.Result : default;
        /// <summary>实际写入 Animator 的身体平移，不包含根节点移动。</summary>
        public Vector3 BodyOffset { get; private set; }
        /// <summary>只读调试数据与累计查询数量用于诊断。</summary>
        public ProbeDebugRecorder DebugRecorder => _debug;
        /// <summary>累计实际物理查询次数，调试绘图不增加它。</summary>
        public int QueryCount => _probe != null ? _probe.QueryCount : 0;
        /// <summary>有效接地状态进入事件。</summary>
        public event Action<GroundContact> GroundedEntered;
        /// <summary>有效接地状态退出事件，参数为最后有效地面。</summary>
        public event Action<GroundContact> GroundedExited;
        /// <summary>脚步开始事件；数据不会被后续求解改写。</summary>
        public event Action<FootIkResult> FootstepStarted;
        /// <summary>脚步停止事件；交替时通知另一脚，离地时通知双脚。</summary>
        public event Action<ProbeOwner> FootstepStopped;

        /// <summary>外部控制器在本帧 IK 前调用；多次调用会累计，下一帧自动消费。</summary>
        public void AddPlatformDisplacement(Vector3 worldDelta)
        { if (IkMath.IsFinite(worldDelta)) _platformDelta += worldDelta; }

        /// <summary>初始化组件并缓存骨骼。无效 Avatar 只报告一次并停用。</summary>
        private void OnEnable() { ResetState(); _steps.Stepped += PublishStep; }
        /// <summary>取消事件和历史状态，暂停时不会残留 Gizmos。</summary>
        private void OnDisable()
        {
            _steps.Stepped -= PublishStep; _steps.Reset(); _debug.Clear(); _body.Reset();
            _left?.Filter.Reset(); _right?.Filter.Reset();
            BodyOffset = Vector3.zero; _ready = false;
        }
        /// <summary>Inspector 关闭调试后立即清除；不在编辑态执行探测。</summary>
        private void OnValidate() { if (!_showDetectionDebug) _debug.Clear(); }

        /// <summary>传送、替换 Avatar 或修改动画状态规则后重建运行状态。</summary>
        public void ResetState()
        {
            _animator = GetComponent<Animator>();
            _ready = _animator != null && _animator.avatar != null && _animator.isHuman;
            if (_ready)
            {
                _left = new FootBoneBinding(_animator, true, transform.forward);
                _right = new FootBoneBinding(_animator, false, transform.forward);
                _ready = _left.IsValid && _right.IsValid && _animator.GetBoneTransform(HumanBodyBones.Hips) != null;
            }
            if (!_ready)
            {
                Debug.LogWarning("iStep 教学版需要有效 Humanoid Avatar 和完整双腿骨骼。", this);
                enabled = false; return;
            }
            _probe = new GroundProbe(_debug); _placement = new FootPlacementSolver(_probe);
            _activation = new IkActivationPolicy(_settings);
            _body.Reset(); _steps.Reset(); _debug.Clear();
            _previousRoot = transform.position; _previousBodyHeight = 0; _motionFrame = -1;
            _platformDelta = Vector3.zero; BodyOffset = Vector3.zero; Ground = default; _wasActive = false;
        }

        /// <summary>统一求解顺序。所有动画数据在第一次写入之前读取。</summary>
        private void OnAnimatorIK(int layerIndex)
        {
            if (!_ready || layerIndex != _settings.AnimatorLayer) return;
            float dt = Mathf.Max(0, Time.deltaTime);
            Vector3 root = transform.position;
            Vector3 up = transform.up;
            _debug.BeginFrame(Time.frameCount, _showDetectionDebug);
            if (_motionFrame != Time.frameCount)
            {
                _framePlatformDelta = _platformDelta; _platformDelta = Vector3.zero;
                _frameVelocity = GroundMotionTracker.RelativeVelocity(root, _previousRoot, _framePlatformDelta, dt);
                _previousRoot = root; _motionFrame = Time.frameCount;
            }
            float verticalSpeed = Vector3.Dot(_frameVelocity, up);
            Vector3 animatedBody = _animator.bodyPosition;
            _left.Read(_animator, _settings.HintStrategy); _right.Read(_animator, _settings.HintStrategy);
            Ground = GroundProbe.SampleBody(_probe, _settings.Probe, root, up);
            bool active = _activation.IsActive(_animator, Ground, _validity, verticalSpeed, _settings.UngroundUpwardSpeed);
            float fade = _activation.Update(active, _settings.ActivationSpeed, dt);
            UpdateGroundEvents(active);

            float limit = Mathf.Max(0.001f, _settings.Body.MaxCorrection) + Mathf.Abs(Vector3.Dot(
                _left.Pose.Position - _right.Pose.Position, transform.forward)) * Mathf.Max(0, _settings.Body.ForwardDistanceGain) * 0.5f;
            float range = Mathf.Max(limit, _settings.Probe.GroundDistance);
            if (Mathf.Abs(_body.Height) < 0.01f) range -= limit * Mathf.Clamp(_settings.Body.RangeTolerance, 0, 0.5f);
            if (active)
            {
                Sample(_left, root, range, verticalSpeed < 0); Sample(_right, root, range, verticalSpeed < 0);
            }
            else { _left.Cache.Reset(); _right.Cache.Reset(); }
            BodyTargets targets = active ? BodyHeightSolver.Solve(_left.Ground, _right.Ground, root, up,
                limit, _settings.Body.AllowRise) : new BodyTargets(0, 0, 0);
            float height = _body.Update(targets.Height, _settings.Body, dt);
            float bodyWeight = Mathf.Clamp01(_settings.Body.Weight);
            Vector3 leftTarget = active ? FootPlacementSolver.Target(_left.Pose, _left.Ground, targets.LeftDown * bodyWeight, up) : _left.Pose.Position;
            Vector3 rightTarget = active ? FootPlacementSolver.Target(_right.Pose, _right.Ground, targets.RightDown * bodyWeight, up) : _right.Pose.Position;
            float crouch = _body.UpdateCrouch(active && (_isCrouching || _activation.IsCrouching(_animator)),
                Vector3.Dot(leftTarget - _left.Pose.Position, up), Vector3.Dot(rightTarget - _right.Pose.Position, up), _settings.Body, dt);
            BodyOffset = up * ((height + _settings.Body.HeightOffset + crouch) * bodyWeight * fade);
            _animator.bodyPosition = animatedBody + BodyOffset;
            float bodyDelta = Vector3.Dot(BodyOffset, up) - _previousBodyHeight;
            _previousBodyHeight = Vector3.Dot(BodyOffset, up);
            ApplyFoot(_left, leftTarget, active, fade, verticalSpeed, bodyDelta, dt);
            ApplyFoot(_right, rightTarget, active, fade, verticalSpeed, bodyDelta, dt);
            if (active) _steps.Update(_left.Result, _right.Result, up, _framePlatformDelta,
                Vector3.ProjectOnPlane(_frameVelocity, up).magnitude, Time.time, _settings.Footsteps);
            else _steps.Reset();
        }

        /// <summary>缓存失效时进行真实查询，否则只标记缓存复用。</summary>
        private void Sample(FootBoneBinding foot, Vector3 root, float range, bool movingDown)
        {
            int key = GroundMotionTracker.ConfigurationKey(_settings.Probe, range, movingDown);
            bool force = _framePlatformDelta.sqrMagnitude > 0 || Mathf.Abs(_body.Height - _previousBodyHeight) > 0.001f;
            if (foot.Cache.NeedsSample(foot.Pose.Position, transform.rotation, _settings.Probe.MovementThreshold, key, force))
            {
                foot.Ground = _placement.Sample(foot.Pose, root, transform.rotation, _settings.Probe, range, movingDown, foot.Owner);
                foot.Cache.Store(foot.Ground, foot.Pose.Position, transform.rotation, key);
            }
            else { foot.Ground = foot.Cache.Ground; _debug.MarkCached(foot.Owner); }
        }

        /// <summary>统一写入单脚位置、旋转和膝盖，左右脚调用完全相同的路径。</summary>
        private void ApplyFoot(FootBoneBinding foot, Vector3 target, bool active, float fade,
            float verticalSpeed, float bodyDelta, float dt)
        {
            Vector3 desired = target - foot.Pose.Position;
            Vector3 offset = foot.Filter.UpdatePosition(desired, transform.up, verticalSpeed, bodyDelta,
                active && foot.Ground.Contact.IsValid, _settings.Motion, dt);
            Vector3 position = foot.Pose.Position + offset;
            bool near = active && foot.Filter.IsNearGround(position, desired, foot.Ground, transform.up, _settings.Motion);
            Quaternion rotation = foot.Filter.UpdateRotation(foot.Ground.Contact.Normal, transform.up,
                active && foot.Ground.Contact.IsValid && (near || !_settings.Motion.RotateOnlyNearGround), _settings.Motion, dt) * foot.Pose.Rotation;
            Vector3 knee = KneeHintSolver.Solve(foot.Pose, foot.Pose.Hip + BodyOffset, position);
            float weight = Mathf.Clamp01(_settings.Weight) * fade;
            _animator.SetIKPosition(foot.Goal, position); _animator.SetIKRotation(foot.Goal, rotation);
            _animator.SetIKHintPosition(foot.Hint, knee);
            _animator.SetIKPositionWeight(foot.Goal, weight); _animator.SetIKRotationWeight(foot.Goal, weight);
            _animator.SetIKHintPositionWeight(foot.Hint, weight);
            foot.Result = new FootIkResult(foot.Owner, position, rotation, knee, active ? foot.Ground : default, near, weight);
        }
        /// <summary>有效接地切换时发布快照，退出时清理延迟脚步。</summary>
        private void UpdateGroundEvents(bool active)
        {
            if (active && !_wasActive) GroundedEntered?.Invoke(Ground);
            if (!active && _wasActive)
            {
                GroundedExited?.Invoke(_lastGround); _steps.Reset();
                FootstepStopped?.Invoke(ProbeOwner.LeftFoot); FootstepStopped?.Invoke(ProbeOwner.RightFoot);
            }
            if (active) _lastGround = Ground;
            _wasActive = active;
        }
        /// <summary>保持原版交替事件语义：一脚开始意味着另一脚停止。</summary>
        private void PublishStep(FootIkResult result)
        {
            FootstepStarted?.Invoke(result);
            FootstepStopped?.Invoke(result.Owner == ProbeOwner.LeftFoot ? ProbeOwner.RightFoot : ProbeOwner.LeftFoot);
        }
        /// <summary>OnDrawGizmos 无需选中对象；此路径完全不访问 Physics。</summary>
        private void OnDrawGizmos()
        {
#if UNITY_EDITOR
            if (!enabled || !_showDetectionDebug || !_ready) return;
            ProbeDebugDrawer.Draw(_debug, _left.Pose, _right.Pose, LeftResult, RightResult);
#endif
        }
    }
}
