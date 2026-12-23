using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEngine;
using UnityEngine.ProBuilder;

public class VirtualPlayerAssetTests
{
    const string k_Folder = "Assets/ProBuilderVirtualPlayerAssetTests";

    ScriptableObject m_Asset;

    [SetUp]
    public void SetUp()
    {
        Assume.That(Directory.Exists(k_Folder), Is.False);
        MultiplayerPlayModeUtility.isMainEditorOverride = false;
    }

    [TearDown]
    public void TearDown()
    {
        MultiplayerPlayModeUtility.isMainEditorOverride = null;

        if (m_Asset != null && !AssetDatabase.Contains(m_Asset))
            UnityEngine.Object.DestroyImmediate(m_Asset);

        if (AssetDatabase.IsValidFolder(k_Folder))
            AssetDatabase.DeleteAsset(k_Folder);
    }

    static IEnumerable LoadRequiredCalls()
    {
        yield return new TestCaseData((Func<ScriptableObject>)(() => FileUtility.LoadRequired<ColorPalette>(k_Folder + "/Color Palette.asset")))
            .SetName("VirtualPlayerAssets_LoadRequiredColorPalette_ReturnsDefaultWithoutCreatingAsset");
        yield return new TestCaseData((Func<ScriptableObject>)(() => FileUtility.LoadRequired<MaterialPalette>(k_Folder + "/Material Palette.asset")))
            .SetName("VirtualPlayerAssets_LoadRequiredMaterialPalette_ReturnsDefaultWithoutCreatingAsset");
    }

    [TestCaseSource(nameof(LoadRequiredCalls))]
    public void VirtualPlayerAssets_LoadRequired_ReturnsDefaultWithoutCreatingAsset(Func<ScriptableObject> loadRequired)
    {
        m_Asset = loadRequired();

        Assert.That(m_Asset, Is.Not.Null);
        Assert.That(AssetDatabase.Contains(m_Asset), Is.False);
        Assert.That(Directory.Exists(k_Folder), Is.False);
    }
}
