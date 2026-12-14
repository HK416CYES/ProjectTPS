using NUnit.Framework;
using UnityEngine;

namespace IStepLearning.Tests
{
    /// <summary>针对几何边界、状态生命周期与实际检测记录的一组回归测试。</summary>
    public sealed class FootIkAlgorithmTests
    {
        private sealed class FakeProbe : IGroundProbe
        {
            public bool Found;
            public Vector3 Normal = Vector3.up;
            public int Count;
            public bool Cast(ProbeTrace query, ProbeSettings settings, out RaycastHit hit)
            {
                Count++;
                hit = new RaycastHit { normal = Normal, point = Vector3.zero, distance = 0.5f };
                return Found;
            }
        }
        private static FootPose Pose(Vector3 foot) => new FootPose(foot, Quaternion.identity,
            foot + Vector3.up, foot + new Vector3(0, 0.5f, 0.1f), Vector3.forward);
        private static FootGround Ground(float y) => new FootGround(
            new GroundContact(true, new Vector3(0, y, 0), Vector3.up, null),
            new Vector3(0, y + 0.1f, 0), new Vector3(0, y, 0));

        /// <summary>无命中时不凭空产生地形位置。</summary>
        [Test] public void NoHitPreservesAnimation()
        {
            var probe = new FakeProbe(); var pose = Pose(new Vector3(0, 0.4f, 0));
            var result = new FootPlacementSolver(probe).Sample(pose, Vector3.zero, Quaternion.identity,
                new ProbeSettings(), 0.7f, false, ProbeOwner.LeftFoot);
            Assert.IsFalse(result.Contact.IsValid);
            Assert.AreEqual(pose.Position, FootPlacementSolver.Target(pose, result, 0, Vector3.up));
            Assert.AreEqual(1, probe.Count);
        }
        /// <summary>超过上限的脚部坡面命中被拒绝。</summary>
        [Test] public void SteepGroundIsRejected()
        {
            var probe = new FakeProbe { Found = true, Normal = Vector3.right };
            var result = new FootPlacementSolver(probe).Sample(Pose(Vector3.up * 0.1f), Vector3.zero,
                Quaternion.identity, new ProbeSettings(), 0.7f, false, ProbeOwner.LeftFoot);
            Assert.IsFalse(result.Contact.IsValid); Assert.AreEqual(2, probe.Count);
        }
        /// <summary>抬起的动画脚不会被直接吸到平地。</summary>
        [Test] public void RaisedAnimationFootIsPreserved()
        { Assert.AreEqual(0.4f, FootPlacementSolver.Target(Pose(Vector3.up * 0.4f), Ground(0), 0, Vector3.up).y, 0.0001f); }
        /// <summary>下降修正不能把目标放到贴地位置之下。</summary>
        [Test] public void FootTargetDoesNotGoBelowGround()
        { Assert.AreEqual(0.1f, FootPlacementSolver.Target(Pose(Vector3.up * 0.2f), Ground(0), -0.5f, Vector3.up).y, 0.0001f); }
        /// <summary>低脚决定身体下降，两脚下降量保持独立。</summary>
        [Test] public void BodyUsesLowerSupport()
        {
            var target = BodyHeightSolver.Solve(Ground(-0.2f), Ground(0), Vector3.zero, Vector3.up, 0.7f, true);
            Assert.AreEqual(-0.2f, target.Height, 0.0001f); Assert.AreEqual(0, target.RightDown);
        }
        /// <summary>两脚都升高时使用较低的高面。</summary>
        [Test] public void BodyRiseCanBeDisabled()
        {
            Assert.AreEqual(0.2f, BodyHeightSolver.Solve(Ground(0.2f), Ground(0.4f), Vector3.zero, Vector3.up, 0.7f, true).Height, 0.0001f);
            Assert.AreEqual(0, BodyHeightSolver.Solve(Ground(0.2f), Ground(0.4f), Vector3.zero, Vector3.up, 0.7f, false).Height);
        }
        /// <summary>退化三角形和超腿长目标不产生 NaN。</summary>
        [Test] public void KneeRemainsFiniteForDegenerateAndUnreachableTargets()
        {
            Assert.IsTrue(IkMath.IsFinite(KneeHintSolver.Solve(Pose(Vector3.zero), Vector3.zero, Vector3.zero)));
            Assert.IsTrue(IkMath.IsFinite(KneeHintSolver.Solve(Pose(Vector3.zero), Vector3.up * 10, Vector3.zero)));
        }
        /// <summary>正常 Hint 的两段距离与输入腿长一致。</summary>
        [Test] public void KneePreservesSegmentLengths()
        {
            var pose = Pose(Vector3.zero);
            Vector3 knee = KneeHintSolver.Solve(pose, pose.Hip, pose.Position);
            Assert.AreEqual(Vector3.Distance(pose.Hip, pose.Knee), Vector3.Distance(pose.Hip, knee), 0.0001f);
            Assert.AreEqual(Vector3.Distance(pose.Position, pose.Knee), knee.magnitude, 0.0001f);
        }
        /// <summary>零时间步不推进平滑；重置后清除速度与旋转。</summary>
        [Test] public void FilterHandlesZeroTimeAndReset()
        {
            var filter = new FootMotionFilter(); var settings = new MotionSettings();
            Assert.AreEqual(Vector3.zero, filter.UpdatePosition(Vector3.up, Vector3.up, 1, 0, true, settings, 0));
            filter.UpdatePosition(Vector3.up, Vector3.up, 1, 0, true, settings, 0.1f);
            filter.Reset(); Assert.AreEqual(Vector3.zero, filter.Offset); Assert.AreEqual(Quaternion.identity, filter.Rotation);
        }
        /// <summary>零偏移通过距离判断，不需要除以目标长度。</summary>
        [Test] public void ContactHandlesZeroOffset()
        { Assert.IsTrue(new FootMotionFilter().IsNearGround(Vector3.up * 0.1f, Vector3.zero, Ground(0), Vector3.up, new MotionSettings())); }
        /// <summary>平台完全承担的位置变化不会被算为主动速度。</summary>
        [Test] public void PlatformMotionIsSubtracted()
        { Assert.AreEqual(Vector3.zero, GroundMotionTracker.RelativeVelocity(Vector3.right, Vector3.zero, Vector3.right, 0.02f)); }
        /// <summary>延迟事件保存触发时的位置；重置会取消待触发事件。</summary>
        [Test] public void DelayedEventsUseSnapshotsAndCanBeCancelled()
        {
            var tracker = new FootstepTracker(); Vector3 received = Vector3.zero; int count = 0;
            tracker.Stepped += result => { received = result.Position; count++; };
            tracker.Enqueue(new FootIkResult(ProbeOwner.LeftFoot, Vector3.one, Quaternion.identity,
                Vector3.zero, Ground(0), true, 1), 0, 1);
            tracker.Flush(0.5f); Assert.AreEqual(0, count);
            tracker.Flush(1); Assert.AreEqual(Vector3.one, received);
            tracker.Enqueue(default, 2, 1); tracker.Reset(); tracker.Flush(4); Assert.AreEqual(1, count);
        }
        /// <summary>同帧追加、跨帧替换、缓存标识和关闭清理符合约定。</summary>
        [Test] public void DebugFrameLifetimeIsCorrect()
        {
            var recorder = new ProbeDebugRecorder(); recorder.BeginFrame(1, true);
            recorder.Record(default); recorder.BeginFrame(1, true); recorder.Record(default);
            Assert.AreEqual(2, recorder.Traces.Count);
            recorder.MarkCached(ProbeOwner.LeftFoot); Assert.IsTrue(recorder.LeftCached);
            recorder.BeginFrame(2, true); Assert.AreEqual(0, recorder.Traces.Count); Assert.IsFalse(recorder.LeftCached);
            recorder.Record(default); recorder.BeginFrame(2, false); Assert.AreEqual(0, recorder.Traces.Count);
        }
        /// <summary>真实 Ray/Sphere/旋转 Box 命中与未命中均记录，调试不增加查询次数。</summary>
        [Test] public void RealQueriesMatchDebugRecords()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                floor.transform.position = new Vector3(10000, -0.5f, 10000);
                floor.transform.localScale = new Vector3(10, 1, 10); Physics.SyncTransforms();
                var recorder = new ProbeDebugRecorder(); var probe = new GroundProbe(recorder);
                var settings = new ProbeSettings(); recorder.BeginFrame(1, true);
                for (int i = 0; i < 3; i++)
                {
                    var query = new ProbeTrace { Shape = (ProbeShape)i, Origin = floor.transform.position + Vector3.up * 3,
                        Direction = Vector3.down, Distance = 5, Radius = 0.2f, HalfExtents = Vector3.one * 0.2f,
                        Rotation = Quaternion.Euler(0, 35, 0) };
                    Assert.IsTrue(probe.Cast(query, settings, out var enabledHit));
                    Assert.AreEqual(1, recorder.Traces.Count);
                    Assert.AreEqual(query.Shape, recorder.Traces[0].Shape);
                    Assert.AreEqual(query.Rotation, recorder.Traces[0].Rotation);
                    Assert.AreEqual(enabledHit.distance, recorder.Traces[0].Hit.distance);
                    recorder.BeginFrame(1, false);
                    Assert.IsTrue(probe.Cast(query, settings, out var disabledHit));
                    Assert.AreEqual(enabledHit.point, disabledHit.point);
                    recorder.BeginFrame(1, true);
                }
                var miss = new ProbeTrace { Origin = Vector3.one * 20000, Direction = Vector3.up, Distance = 1 };
                Assert.IsFalse(probe.Cast(miss, settings, out _));
                Assert.AreEqual(7, probe.QueryCount); Assert.AreEqual(1, recorder.Traces.Count);
                Assert.IsFalse(recorder.Traces[0].HasHit);
            }
            finally { Object.DestroyImmediate(floor); }
        }

        /// <summary>真实地形上的完整几何输出不受调试开关影响。</summary>
        [Test] public void DebugDoesNotChangeSolverOutput()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                floor.transform.position = new Vector3(12000, -0.5f, 12000);
                floor.transform.localScale = new Vector3(5, 1, 5); Physics.SyncTransforms();
                var root = new Vector3(12000, 0, 12000); var pose = Pose(root + Vector3.up * 0.1f);
                var recorder = new ProbeDebugRecorder(); var probe = new GroundProbe(recorder);
                var solver = new FootPlacementSolver(probe); var settings = new ProbeSettings();
                recorder.BeginFrame(1, true);
                var enabled = solver.Sample(pose, root, Quaternion.identity, settings, 0.7f, false, ProbeOwner.LeftFoot);
                int count = probe.QueryCount; Assert.AreEqual(2, recorder.Traces.Count);
                recorder.BeginFrame(2, false);
                var disabled = solver.Sample(pose, root, Quaternion.identity, settings, 0.7f, false, ProbeOwner.LeftFoot);
                Assert.AreEqual(enabled.GluedPosition, disabled.GluedPosition);
                Assert.AreEqual(enabled.Contact.Normal, disabled.Contact.Normal);
                Assert.AreEqual(count * 2, probe.QueryCount); Assert.AreEqual(0, recorder.Traces.Count);
            }
            finally { Object.DestroyImmediate(floor); }
        }

        /// <summary>静止脚复用缓存；参数或平台姿态改变后必须重新查询。</summary>
        [Test] public void GroundCacheInvalidatesForSettingsAndPlatformMotion()
        {
            var platform = new GameObject("Cache test platform");
            try
            {
                var tracker = new GroundMotionTracker();
                var ground = new FootGround(new GroundContact(true, Vector3.zero, Vector3.up, platform.transform), Vector3.up, Vector3.zero);
                tracker.Store(ground, Vector3.zero, Quaternion.identity, 10);
                Assert.IsFalse(tracker.NeedsSample(Vector3.zero, Quaternion.identity, 0.01f, 10, false));
                Assert.IsTrue(tracker.NeedsSample(Vector3.zero, Quaternion.identity, 0.01f, 11, false));
                platform.transform.rotation = Quaternion.Euler(0, 10, 0);
                Assert.IsTrue(tracker.NeedsSample(Vector3.zero, Quaternion.identity, 0.01f, 10, false));
                tracker.Reset(); Assert.IsTrue(tracker.NeedsSample(Vector3.zero, Quaternion.identity, 0.01f, 10, false));
            }
            finally { Object.DestroyImmediate(platform); }
        }
    }
}
