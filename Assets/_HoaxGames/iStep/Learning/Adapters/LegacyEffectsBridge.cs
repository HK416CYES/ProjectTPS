using UnityEngine;

namespace IStepLearning
{
    /// <summary>可选旧版特效桥接。核心程序集不需要知道 HoaxGames 的任何类型。</summary>
    [AddComponentMenu("iStep Learning/Legacy Effects Bridge")]
    public sealed class LegacyEffectsBridge : MonoBehaviour
    {
        [SerializeField, Tooltip("教学版脚 IK 控制器。")]
        private FootIkController _controller;
        [SerializeField, Tooltip("左脚开始时播放的原版 EffectsPlayer。")]
        private HoaxGames.EffectsPlayer _leftEffects;
        [SerializeField, Tooltip("右脚开始时播放的原版 EffectsPlayer。")]
        private HoaxGames.EffectsPlayer _rightEffects;
        [SerializeField, Tooltip("有效接地时播放的效果，可留空。")]
        private HoaxGames.EffectsPlayer _landingEffects;
        /// <summary>启用时订阅，未指定 Controller 时从当前对象查找。</summary>
        private void OnEnable()
        {
            if (_controller == null) _controller = GetComponent<FootIkController>();
            if (_controller == null) return;
            _controller.FootstepStarted += Play; _controller.FootstepStopped += Stop;
            _controller.GroundedEntered += Land;
        }
        /// <summary>对称解除事件，避免禁用后重复播放。</summary>
        private void OnDisable()
        {
            if (_controller == null) return;
            _controller.FootstepStarted -= Play; _controller.FootstepStopped -= Stop;
            _controller.GroundedEntered -= Land;
        }
        /// <summary>每次创建旧版结果实例，避免其延迟逻辑读取后续帧被覆盖的数据。</summary>
        private void Play(FootIkResult result)
        {
            var effects = result.Owner == ProbeOwner.LeftFoot ? _leftEffects : _rightEffects;
            if (effects == null) return;
            effects.play(new HoaxGames.IKResult(result.Position, result.Ground.GluedPosition, result.IsNearGround,
                result.Ground.SurfacePoint, result.Ground.SurfacePoint, result.Ground.Contact.Normal,
                result.Ground.Contact.Surface, result.Ground.SecondarySurface));
        }
        /// <summary>保持旧版停止事件语义。</summary>
        private void Stop(ProbeOwner owner)
        { var effects = owner == ProbeOwner.LeftFoot ? _leftEffects : _rightEffects; if (effects != null) effects.stop(); }
        /// <summary>将接地值快照转换为旧版接地结果。</summary>
        private void Land(GroundContact result)
        {
            if (_landingEffects != null) _landingEffects.play(new HoaxGames.GroundedResult(true, true,
                result.Surface, result.Point, result.Point, result.Normal));
        }
    }
}
