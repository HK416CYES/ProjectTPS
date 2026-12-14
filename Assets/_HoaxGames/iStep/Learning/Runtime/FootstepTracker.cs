using System;
using System.Collections.Generic;
using UnityEngine;

namespace IStepLearning
{
    /// <summary>通过位移与贴地距离产生交替脚步；延迟队列保存值快照而非可变求解状态。</summary>
    public sealed class FootstepTracker
    {
        private struct Pending { public float Time; public FootIkResult Result; }
        private readonly Queue<Pending> _pending = new Queue<Pending>(8);
        private Vector3 _leftPrevious;
        private Vector3 _rightPrevious;
        private float _leftDistance;
        private float _rightDistance;
        private bool _initialized;
        private ProbeOwner _last = ProbeOwner.Body;
        /// <summary>触发一侧落步；另一侧停止事件由 Controller 转发。</summary>
        public event Action<FootIkResult> Stepped;

        /// <summary>更新距离和延迟事件；平台位移从距离累计中扣除。</summary>
        public void Update(FootIkResult left, FootIkResult right, Vector3 up, Vector3 platformDelta,
            float speed, float time, FootstepSettings settings)
        {
            if (!settings.Enabled) { Reset(); return; }
            if (!_initialized)
            { _leftPrevious = left.Position; _rightPrevious = right.Position; _initialized = true; }
            _leftDistance += Vector3.ProjectOnPlane(left.Position - _leftPrevious - platformDelta, up).magnitude;
            _rightDistance += Vector3.ProjectOnPlane(right.Position - _rightPrevious - platformDelta, up).magnitude;
            _leftPrevious = left.Position; _rightPrevious = right.Position;
            if (speed < 0.01f)
            { _last = ProbeOwner.Body; _leftDistance = _rightDistance = 0; }
            float step = Mathf.Max(0.001f, settings.StepLength);
            if (_last != ProbeOwner.LeftFoot && _leftDistance >= step && CanStep(left, up, settings))
                Enqueue(left, time, settings.Delay);
            else if (_last != ProbeOwner.RightFoot && _rightDistance >= step && CanStep(right, up, settings))
                Enqueue(right, time, settings.Delay);
            Flush(time);
        }
        /// <summary>安排值快照；事件时间使用调用者提供的时间，便于确定性测试。</summary>
        public void Enqueue(FootIkResult result, float time, float delay)
        {
            _pending.Enqueue(new Pending { Time = time + Mathf.Max(0, delay), Result = result });
            _last = result.Owner; _leftDistance = _rightDistance = 0;
        }
        /// <summary>发布已经到期的事件，不查询当前脚状态。</summary>
        public void Flush(float time)
        { while (_pending.Count > 0 && _pending.Peek().Time <= time) Stepped?.Invoke(_pending.Dequeue().Result); }
        /// <summary>清理离地或禁用前的事件，防止空中播放旧脚步。</summary>
        public void Reset()
        { _pending.Clear(); _initialized = false; _leftDistance = _rightDistance = 0; _last = ProbeOwner.Body; }
        /// <summary>事件要求真实命中、有效权重以及脚目标接近地面。</summary>
        private static bool CanStep(FootIkResult result, Vector3 up, FootstepSettings settings) =>
            result.Ground.Contact.IsValid && result.Weight > 0.01f &&
            Mathf.Abs(Vector3.Dot(result.Position - result.Ground.GluedPosition, up)) <= Mathf.Max(0, settings.ContactTolerance);
    }
}
