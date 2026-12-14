using UnityEngine;

namespace IStepLearning
{
    /// <summary>教学场景驱动。只移动已有对象，不在运行时创建场景或资源。</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class FootIkDemoDirector : MonoBehaviour
    {
        /// <summary>新版角色根节点。</summary>
        [Tooltip("新版角色根节点。")]
        public FootIkController Learning;
        /// <summary>关闭倾斜的原版对照角色。</summary>
        [Tooltip("关闭倾斜的原版对照角色。")]
        public HoaxGames.FootIK Original;
        /// <summary>编辑器中已创建的移动平台。</summary>
        [Tooltip("编辑器中已创建的移动平台。")]
        public Transform Platform;
        /// <summary>观察角色的相机。</summary>
        [Tooltip("观察角色的相机。")]
        public Camera ViewCamera;
        /// <summary>自动轮换演示；关闭后可用按钮选择。</summary>
        [Tooltip("自动轮换演示；关闭后可用按钮选择。")]
        public bool AutoCycle = true;
        /// <summary>每个演示停留的秒数。</summary>
        [Tooltip("每个演示停留的秒数。")]
        public float SecondsPerMode = 10;
        private readonly string[] _names = { "Flat / Idle", "Uneven support", "Stairs / Walk", "Slope / Walk", "Jump / Fade", "Crouch", "Moving platform" };
        private int _mode;
        private float _elapsed;
        private Animator _learningAnimator;
        private Animator _originalAnimator;
        private Vector3 _lastPlatformLearning;
        private Vector3 _lastPlatformOriginal;
        private bool _platformInitialized;
        private int _steps;
        /// <summary>当前演示索引，供自动验证读取。</summary>
        public int Mode => _mode;
        /// <summary>运行后缓存动画并订阅脚步计数。</summary>
        private void Start()
        {
            _learningAnimator = Learning.GetComponent<Animator>();
            _originalAnimator = Original.GetComponent<Animator>();
            Learning.FootstepStarted += CountStep;
            SetMode(0);
        }
        /// <summary>释放订阅。</summary>
        private void OnDestroy() { if (Learning != null) Learning.FootstepStarted -= CountStep; }
        /// <summary>统计事件，用于观察平台静止站立时不应产生连续脚步。</summary>
        private void CountStep(FootIkResult result) { _steps++; }
        /// <summary>选择演示并重置新旧角色，保证比较从同一动画相位开始。</summary>
        public void SetMode(int mode)
        {
            _mode = Mathf.Clamp(mode, 0, _names.Length - 1); _elapsed = 0; _steps = 0;
            _platformInitialized = false;
            if (_learningAnimator == null) return;
            string state = _mode == 2 || _mode == 3 ? "Walk" : _mode == 4 ? "Jump" : _mode == 5 ? "Crouch" : "Idle";
            _learningAnimator.Play(state, 0, 0); _originalAnimator.Play(state, 0, 0);
            Learning.ResetState(); Original.reinitialize();
        }
        /// <summary>移动根节点是示例控制器的职责，不属于 IK 算法。</summary>
        private void Update()
        {
            if (_learningAnimator == null) return;
            _elapsed += Time.deltaTime;
            if (AutoCycle && _elapsed >= Mathf.Max(2, SecondsPerMode)) SetMode((_mode + 1) % _names.Length);
            float z = 0; float y = 0;
            if (_mode == 1 || _mode == 5) z = 3;
            if (_mode == 2)
            {
                float progress = Mathf.PingPong(_elapsed * 0.65f, 2.9f);
                z = 5.5f + progress;
                y = Mathf.Floor(Mathf.Clamp(progress, 0, 2.99f) / 0.6f) * 0.12f;
            }
            if (_mode == 3) { z = 12 + Mathf.Sin(_elapsed * 0.5f) * 1.4f; y = 0.4f + (z - 12) * Mathf.Tan(12 * Mathf.Deg2Rad); }
            if (_mode == 4) { z = 16; y = Mathf.Max(0, Mathf.Sin(_elapsed * 2)) * 0.8f; }
            Learning.Validity = _mode == 4 && y > 0.05f ? IkValidity.ForceInvalid : IkValidity.CheckGrounded;
            Original.setIsValidAndShouldCheckForGrounded(_mode == 4 && y > 0.05f
                ? HoaxGames.FootIK.ValidationType.FORCE_INVALID : HoaxGames.FootIK.ValidationType.CHECK_IS_GROUNDED);
            Learning.IsCrouching = _mode == 5; Original.setActivateCrouchingBehaviour(_mode == 5);
            if (_mode == 6)
            {
                Platform.position = new Vector3(0, 0.3f + Mathf.Sin(_elapsed) * 0.15f, 20);
                Platform.rotation = Quaternion.Euler(0, Mathf.Sin(_elapsed * 0.5f) * 15, Mathf.Sin(_elapsed * 0.7f) * 8);
                Vector3 l = Platform.TransformPoint(new Vector3(-0.3f, 0.5f, 0));
                Vector3 r = Platform.TransformPoint(new Vector3(0.3f, 0.5f, 0));
                if (_platformInitialized)
                { Learning.AddPlatformDisplacement(l - _lastPlatformLearning); Original.characterExternalMovingPlatformOffsetVec = r - _lastPlatformOriginal; }
                Learning.transform.position = l; Original.transform.position = r;
                _lastPlatformLearning = l; _lastPlatformOriginal = r; _platformInitialized = true;
                z = 20;
            }
            else
            {
                Learning.transform.position = new Vector3(-1.5f, y, z);
                Original.transform.position = new Vector3(1.5f, y, z);
            }
            // 两角色保持直立，脚踝独立适配坡面，便于观察没有脊柱倾斜的结果。
            Learning.transform.rotation = Original.transform.rotation = Quaternion.identity;
            if (ViewCamera != null)
            {
                ViewCamera.transform.position = new Vector3(5, 3.2f, z - 5);
                ViewCamera.transform.LookAt(new Vector3(0, 0.9f + y, z));
            }
        }
        /// <summary>简单教学控制面板，避免引入输入系统和业务 UI 依赖。</summary>
        private void OnGUI()
        {
            Matrix4x4 previousMatrix = GUI.matrix;
            float scale = Mathf.Max(1, Screen.width / 1280f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUILayout.BeginArea(new Rect(12, 12, 370, 320), GUI.skin.box);
            GUILayout.Label("iStep Learning | left: new / right: original");
            GUILayout.Label("Original: all spine/movement leaning disabled");
            AutoCycle = GUILayout.Toggle(AutoCycle, "Auto cycle");
            if (Learning != null) Learning.ShowDetectionDebug = GUILayout.Toggle(Learning.ShowDetectionDebug, "Scene detection Gizmos");
            for (int i = 0; i < _names.Length; i++) if (GUILayout.Button((i == _mode ? "> " : "") + _names[i])) { AutoCycle = false; SetMode(i); }
            GUILayout.Label("Footsteps: " + _steps + " | Open Scene + Gizmos to inspect casts");
            GUILayout.EndArea();
            GUI.matrix = previousMatrix;
        }
    }
}
