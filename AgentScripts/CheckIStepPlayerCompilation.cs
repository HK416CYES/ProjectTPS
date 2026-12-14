using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Compilation;

/// <summary>使用 Unity 编译服务检查核心 Player 分支，不构建游戏或修改工程设置。</summary>
public static class CheckIStepPlayerCompilation
{
    /// <summary>仅生成临时验证程序集；明确排除编辑器和旧版脚本引用。</summary>
    public static async Task<object> Run()
    {
        var sources = Directory.GetFiles("Assets/_HoaxGames/iStep/Learning/Runtime", "*.cs");
#pragma warning disable CS0618
        var builder = new AssemblyBuilder("Temp/IStepLearningPlayerCheck.dll", sources);
        builder.flags = AssemblyBuilderFlags.None;
        builder.buildTarget = EditorUserBuildSettings.activeBuildTarget;
        if (builder.defaultDefines.Contains("UNITY_EDITOR")) throw new Exception("Unexpected editor define");
        builder.excludeReferences = builder.defaultReferences.Where(path =>
            Path.GetFileName(path).Contains("Editor") || Path.GetFileName(path).StartsWith("IStepLearning") ||
            Path.GetFileName(path).StartsWith("Assembly-CSharp")).ToArray();
        var completed = new TaskCompletionSource<CompilerMessage[]>();
        builder.buildFinished += (path, messages) => completed.TrySetResult(messages);
        if (!builder.Build()) throw new Exception("Unity refused compilation");
        var result = await completed.Task;
        var errors = result.Where(m => m.type == CompilerMessageType.Error).Select(m => m.message).ToArray();
        if (errors.Length > 0) throw new Exception(string.Join("\n", errors));
        return new { success = true, sourceFiles = sources.Length, editorSymbol = false };
#pragma warning restore CS0618
    }
}
