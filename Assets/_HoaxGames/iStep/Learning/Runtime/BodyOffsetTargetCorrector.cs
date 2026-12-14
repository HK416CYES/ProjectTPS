using UnityEngine;

namespace IStepLearning
{
    /// <summary>把身体平移应用或反向补偿到独立 IK 目标，适用于手部和武器目标。</summary>
    public sealed class BodyOffsetTargetCorrector : MonoBehaviour
    {
        [SerializeField, Tooltip("提供身体偏移的脚 IK 控制器。")]
        private FootIkController _controller;
        [SerializeField, Tooltip("取反用于抵消身体平移。")]
        private bool _negate = true;
        [SerializeField, Tooltip("勾选后由其他 IK 系统在合适时机调用 ApplyCorrection。")]
        private bool _manualUpdate;
        private Vector3 _localStart;
        private Vector3 _worldStart;
        /// <summary>保存初始基准；每次计算基于它，避免偏移逐帧累积。</summary>
        private void Awake() { _localStart = transform.localPosition; _worldStart = transform.position; }
        /// <summary>默认在动画求解之后补偿，其他系统可选择手动调用。</summary>
        private void LateUpdate() { if (!_manualUpdate) ApplyCorrection(); }
        /// <summary>把父级局部基准正确转换为世界位置，再施加世界空间身体偏移。</summary>
        public void ApplyCorrection()
        {
            Vector3 baseline = transform.parent != null ? transform.parent.TransformPoint(_localStart) : _worldStart;
            Vector3 offset = _controller != null && _controller.isActiveAndEnabled ? _controller.BodyOffset : Vector3.zero;
            transform.position = baseline + offset * (_negate ? -1 : 1);
        }
        /// <summary>禁用时恢复初始局部位置。</summary>
        private void OnDisable() { transform.localPosition = _localStart; }
    }
}
