using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

class ShaderCompilationTests
{
    const string k_ShaderFolder = "Packages/com.unity.probuilder/Content/Shader";

    // Program blocks, comments and string literals are removed before searching for fixed-function commands, so
    // HLSL code and tag values cannot match.
    static readonly Regex k_NonShaderLabText = new Regex(
        @"(CGPROGRAM|CGINCLUDE|HLSLPROGRAM|HLSLINCLUDE).*?(ENDCG|ENDHLSL)|//[^\n]*|/\*.*?\*/|""[^""\n]*""",
        RegexOptions.Singleline);

    // Fixed-function ShaderLab commands that recent editors reject or ignore. Color is left out because it is also a
    // property type.
    static readonly Regex k_FixedFunctionCommand = new Regex(
        @"^\s*(Lighting|SeparateSpecular|ColorMaterial|AlphaTest|Fog|Material|BindChannels|SetTexture)\b",
        RegexOptions.IgnoreCase | RegexOptions.Multiline);

    static IEnumerable<string> ShaderAssetPaths()
    {
        return AssetDatabase.FindAssets("t:Shader", new[] { k_ShaderFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".shader"))
            .Distinct()
            .OrderBy(path => path);
    }

    static string ResolveDiskPath(string assetPath)
    {
        var package = PackageInfo.FindForAssetPath(assetPath);

        if (package == null)
            return assetPath;

        return package.resolvedPath + assetPath.Substring(package.assetPath.Length);
    }

    [Test]
    public void ShaderFolderContainsShaders()
    {
        Assert.That(ShaderAssetPaths(), Is.Not.Empty, k_ShaderFolder);
    }

    // UUM-166423
    [Test]
    [TestCaseSource(nameof(ShaderAssetPaths))]
    public void ShaderHasNoCompileErrors(string shaderAssetPath)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderAssetPath);
        Assert.That(shader, Is.Not.Null, shaderAssetPath);

        var errors = ShaderUtil.GetShaderMessages(shader)
            .Where(message => message.severity == ShaderCompilerMessageSeverity.Error)
            .Select(message => $"{message.message} (line {message.line})");

        Assert.That(errors, Is.Empty, shaderAssetPath);
    }

    // UUM-166423
    [Test]
    [TestCaseSource(nameof(ShaderAssetPaths))]
    public void ShaderHasNoFixedFunctionCommands(string shaderAssetPath)
    {
        var diskPath = ResolveDiskPath(shaderAssetPath);
        Assert.That(File.Exists(diskPath), Is.True, diskPath);

        var shaderLab = k_NonShaderLabText.Replace(File.ReadAllText(diskPath), string.Empty);
        var commands = k_FixedFunctionCommand.Matches(shaderLab)
            .Cast<Match>()
            .Select(match => match.Value.Trim());

        Assert.That(commands, Is.Empty, shaderAssetPath);
    }
}
