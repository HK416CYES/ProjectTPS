using System;
using UnityEngine;

namespace IStepLearning
{
    /// <summary>位置插值方式。SmoothDamp 保存速度，指数插值只保存当前偏移。</summary>
    public enum PositionInterpolation { Exponential, SmoothDamp }
    /// <summary>决定膝盖弯曲平面的参考方向。</summary>
    public enum KneeHintStrategy { AnimationHint, Bones, BonesAndFoot }
    /// <summary>控制脚 IK 是否允许工作；ForceValid 仍执行单脚地形探测。</summary>
    public enum IkValidity { CheckGrounded, ForceValid, ForceInvalid }

    /// <summary>所有距离为世界单位；默认适用于单位缩放、根节点位于脚底的人形角色。</summary>
    [Serializable]
    public sealed class FootIkSettings
    {
        /// <summary>整体接地、脚掌尺寸与碰撞过滤。</summary>
        [Tooltip("整体接地、脚掌尺寸与碰撞过滤。")]
        public ProbeSettings Probe = new ProbeSettings();
        /// <summary>身体高度和蹲姿补偿，不包含任何倾斜。</summary>
        [Tooltip("身体高度和蹲姿补偿，不包含任何倾斜。")]
        public BodySettings Body = new BodySettings();
        /// <summary>位置平滑、外推和防穿地。</summary>
        [Tooltip("位置平滑、外推和防穿地。")]
        public MotionSettings Motion = new MotionSettings();
        /// <summary>膝盖弯曲方向的来源。</summary>
        [Tooltip("膝盖弯曲方向的来源。")]
        public KneeHintStrategy HintStrategy = KneeHintStrategy.AnimationHint;
        /// <summary>Animator IK Pass 所在层。</summary>
        [Tooltip("Animator IK Pass 所在层。")]
        [Min(0)] public int AnimatorLayer;
        /// <summary>脚位置、旋转和膝盖 Hint 的共同权重。</summary>
        [Tooltip("脚位置、旋转和膝盖 Hint 的共同权重。")]
        [Range(0, 1)] public float Weight = 1;
        /// <summary>离地或恢复时的权重变化速率，单位为每秒。</summary>
        [Tooltip("离地或恢复时的权重变化速率，单位为每秒。")]
        [Min(0.01f)] public float ActivationSpeed = 8;
        /// <summary>向上速度超过此值则视为离地；非正值禁用此判断。</summary>
        [Tooltip("向上速度超过此值则视为离地；非正值禁用此判断。")]
        public float UngroundUpwardSpeed = -1;
        /// <summary>这些动画状态生效时脚 IK 渐退。填写短状态名称。</summary>
        [Tooltip("这些动画状态生效时脚 IK 渐退。填写短状态名称。")]
        public AnimationStateRule[] DisabledStates = Array.Empty<AnimationStateRule>();
        /// <summary>这些动画状态生效时启用蹲姿补偿。</summary>
        [Tooltip("这些动画状态生效时启用蹲姿补偿。")]
        public AnimationStateRule[] CrouchingStates = Array.Empty<AnimationStateRule>();
        /// <summary>脚步事件的距离、接地容差与延迟。</summary>
        [Tooltip("脚步事件的距离、接地容差与延迟。")]
        public FootstepSettings Footsteps = new FootstepSettings();
    }

    /// <summary>指定某一 Animator 层上的短状态名；初始化时转换为哈希。</summary>
    [Serializable]
    public sealed class AnimationStateRule
    {
        /// <summary>Animator 层索引。</summary>
        [Tooltip("Animator 层索引。")]
        [Min(0)] public int Layer;
        /// <summary>状态短名称，例如 Jump，不包含层路径。</summary>
        [Tooltip("状态短名称，例如 Jump，不包含层路径。")]
        public string StateName = "Jump";
    }

    /// <summary>地形探测配置。BoxCast 使用角色朝向，脚高表示脚 IK 点到脚底的间隙。</summary>
    [Serializable]
    public sealed class ProbeSettings
    {
        /// <summary>地面层；应排除角色自身碰撞体。</summary>
        [Tooltip("地面层；应排除角色自身碰撞体。")]
        public LayerMask Layers = 1;
        /// <summary>是否把触发器视为地面。</summary>
        [Tooltip("是否把触发器视为地面。")]
        public QueryTriggerInteraction Triggers = QueryTriggerInteraction.Ignore;
        /// <summary>根节点接地球扫的半径。</summary>
        [Tooltip("根节点接地球扫的半径。")]
        [Min(0.001f)] public float GroundRadius = 0.2f;
        /// <summary>根节点上下的接地检测范围。</summary>
        [Tooltip("根节点上下的接地检测范围。")]
        [Min(0.001f)] public float GroundDistance = 0.7f;
        /// <summary>脚底到 IK 点的高度。</summary>
        [Tooltip("脚底到 IK 点的高度。")]
        [Min(0.001f)] public float FootHeight = 0.1f;
        /// <summary>脚掌盒体前后长度。</summary>
        [Tooltip("脚掌盒体前后长度。")]
        [Min(0.001f)] public float FootLength = 0.24f;
        /// <summary>脚掌盒体左右宽度。</summary>
        [Tooltip("脚掌盒体左右宽度。")]
        [Min(0.001f)] public float FootWidth = 0.085f;
        /// <summary>盒体沿角色前方移动的距离。</summary>
        [Tooltip("盒体沿角色前方移动的距离。")]
        public float ForwardBias = 0.065f;
        /// <summary>脚目标允许向上修正的范围。</summary>
        [Tooltip("脚目标允许向上修正的范围。")]
        [Min(0.001f)] public float MaxStepUp = 0.5f;
        /// <summary>检测起点额外向上抬高的余量；不接受负值。</summary>
        [Tooltip("检测起点额外向上抬高的余量；不接受负值。")]
        [Min(0)] public float CastMargin = 0.05f;
        /// <summary>超过此坡角的脚部命中视为无效。</summary>
        [Tooltip("超过此坡角的脚部命中视为无效。")]
        [Range(0, 89)] public float MaxGroundAngle = 81;
        /// <summary>坡面几何补偿使用的角度上限，避免余弦接近零。</summary>
        [Tooltip("坡面几何补偿使用的角度上限，避免余弦接近零。")]
        [Range(0, 85)] public float MaxGeometryAngle = 79;
        /// <summary>每只脚的位移超过此距离时重新检测；0 表示每帧检测。</summary>
        [Tooltip("每只脚的位移超过此距离时重新检测；0 表示每帧检测。")]
        [Min(0)] public float MovementThreshold = 0.003f;
        /// <summary>下行时按动画脚尖倾角增加脚高，降低脚尖穿地。</summary>
        [Tooltip("下行时按动画脚尖倾角增加脚高，降低脚尖穿地。")]
        [Range(0, 1)] public float AutomaticFootHeight = 0.7f;
    }

    /// <summary>仅沿角色 up 轴调整身体，不移动根节点或碰撞体。</summary>
    [Serializable]
    public sealed class BodySettings
    {
        /// <summary>身体补偿权重；0 表示只调脚，不调身体。</summary>
        [Tooltip("身体补偿权重；0 表示只调脚，不调身体。")]
        [Range(0, 1)] public float Weight = 1;
        /// <summary>最大身体修正距离和可接受双脚高差。</summary>
        [Tooltip("最大身体修正距离和可接受双脚高差。")]
        [Min(0.001f)] public float MaxCorrection = 0.7f;
        /// <summary>双脚前后距离对身体修正范围的增益。</summary>
        [Tooltip("双脚前后距离对身体修正范围的增益。")]
        [Min(0)] public float ForwardDistanceGain;
        /// <summary>身体接近零偏移时缩小检测范围的比例，避免边缘反复进入。</summary>
        [Tooltip("身体接近零偏移时缩小检测范围的比例，避免边缘反复进入。")]
        [Range(0, 0.5f)] public float RangeTolerance = 0.05f;
        /// <summary>两脚都踩到高处时允许身体升高。</summary>
        [Tooltip("两脚都踩到高处时允许身体升高。")]
        public bool AllowRise = true;
        /// <summary>额外身体高度，不改变角色根节点。</summary>
        [Tooltip("额外身体高度，不改变角色根节点。")]
        public float HeightOffset;
        /// <summary>蹲姿时额外补偿的容忍比例；1 表示不额外抬高身体。</summary>
        [Tooltip("蹲姿时额外补偿的容忍比例；1 表示不额外抬高身体。")]
        [Range(0, 1)] public float CrouchTolerance;
        /// <summary>身体高度响应速率。</summary>
        [Tooltip("身体高度响应速率。")]
        [Min(0.01f)] public float Stiffness = 8;
        /// <summary>身体高度插值方式。</summary>
        [Tooltip("身体高度插值方式。")]
        public PositionInterpolation Interpolation;
    }

    /// <summary>平滑及贴地控制；外推缩短台阶响应滞后，不预测下一步落脚点。</summary>
    [Serializable]
    public sealed class MotionSettings
    {
        /// <summary>脚部位置插值方式。</summary>
        [Tooltip("脚部位置插值方式。")]
        public PositionInterpolation Interpolation;
        /// <summary>脚部位置响应速率。</summary>
        [Tooltip("脚部位置响应速率。")]
        [Min(0.01f)] public float PositionStiffness = 8;
        /// <summary>脚踝旋转响应速率。</summary>
        [Tooltip("脚踝旋转响应速率。")]
        [Min(0.01f)] public float RotationStiffness = 8;
        /// <summary>上行时对向上目标变化的外推倍率。</summary>
        [Tooltip("上行时对向上目标变化的外推倍率。")]
        [Min(0)] public float UpwardExtrapolation = 1;
        /// <summary>下行时对向上目标变化的外推倍率。</summary>
        [Tooltip("下行时对向上目标变化的外推倍率。")]
        [Min(0)] public float DownwardExtrapolation = 2.5f;
        /// <summary>上行期间脚目标回落的外推倍率；0 禁用。</summary>
        [Tooltip("上行期间脚目标回落的外推倍率；0 禁用。")]
        [Min(0)] public float PullDownExtrapolation;
        /// <summary>身体下降时纠正脚部过量下降的速率；0 禁用。</summary>
        [Tooltip("身体下降时纠正脚部过量下降的速率；0 禁用。")]
        [Min(0)] public float AntiIntersectionStiffness = 50;
        /// <summary>脚偏移接近目标的比例达到此值时允许贴坡旋转。</summary>
        [Tooltip("脚偏移接近目标的比例达到此值时允许贴坡旋转。")]
        [Range(0, 1)] public float ContactProgress = 0.7f;
        /// <summary>脚目标与贴地目标的竖直距离容差。</summary>
        [Tooltip("脚目标与贴地目标的竖直距离容差。")]
        [Min(0)] public float ContactDistance = 0.055f;
        /// <summary>仅接近接触时适配脚踝旋转，保留摆腿动画。</summary>
        [Tooltip("仅接近接触时适配脚踝旋转，保留摆腿动画。")]
        public bool RotateOnlyNearGround = true;
        /// <summary>脚踝相对动画姿态允许增加的最大坡面旋转。</summary>
        [Tooltip("脚踝相对动画姿态允许增加的最大坡面旋转。")]
        [Range(0, 89)] public float MaxAnkleAngle = 60;
    }

    /// <summary>基于接近地面和移动距离的脚步事件配置。</summary>
    [Serializable]
    public sealed class FootstepSettings
    {
        /// <summary>是否发布脚步事件。</summary>
        [Tooltip("是否发布脚步事件。")]
        public bool Enabled = true;
        /// <summary>同一脚累计水平移动超过此值才允许落步事件。</summary>
        [Tooltip("同一脚累计水平移动超过此值才允许落步事件。")]
        [Min(0.001f)] public float StepLength = 0.7f;
        /// <summary>接近贴地目标的高度容差。</summary>
        [Tooltip("接近贴地目标的高度容差。")]
        [Min(0)] public float ContactTolerance = 0.05f;
        /// <summary>事件延迟秒数；保留触发瞬间的数据快照。</summary>
        [Tooltip("事件延迟秒数；保留触发瞬间的数据快照。")]
        [Min(0)] public float Delay;
    }
}
