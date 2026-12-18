using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEditor.SettingsManagement;
using UnityEngine.TestTools;

public class VirtualPlayerSettingsTests
{
    const string k_Key = "tests.virtualPlayerSettings";

    Settings m_Settings;
    string m_Path;
    string m_SavedJson;

    [SetUp]
    public void SetUp()
    {
        MultiplayerPlayModeUtility.isMainEditorOverride = false;
        m_Settings = ProBuilderSettings.CreateSettings();
        m_Path = m_Settings.GetRepository(SettingsScope.Project).path;
        m_SavedJson = ReadSettingsFile();
    }

    [TearDown]
    public void TearDown()
    {
        MultiplayerPlayModeUtility.isMainEditorOverride = null;
    }

    string ReadSettingsFile()
    {
        return File.Exists(m_Path) ? File.ReadAllText(m_Path) : null;
    }

    [Test]
    public void VirtualPlayerSettings_ProjectRepository_IsFoundByType()
    {
        Assert.That(m_Settings.GetRepository(SettingsScope.Project), Is.TypeOf<PackageSettingsRepository>());

        m_Settings.Set(k_Key, true, SettingsScope.Project);

        Assert.That(m_Settings.Get(k_Key, SettingsScope.Project, false), Is.True);
        LogAssert.NoUnexpectedReceived();
    }

    [Test]
    public void VirtualPlayerSettings_PrefSetValue_KeepsValueWithoutWritingFile()
    {
        var pref = new Pref<bool>(m_Settings, k_Key, false);

        pref.SetValue(true, true);

        Assert.That(pref.value, Is.True);
        Assert.That(ReadSettingsFile(), Is.EqualTo(m_SavedJson));
    }

    [Test]
    public void VirtualPlayerSettings_Save_DoesNotWriteFile()
    {
        ProBuilderSettings.Set(k_Key, !ProBuilderSettings.Get(k_Key, SettingsScope.Project, false));

        ProBuilderSettings.Save();

        Assert.That(ReadSettingsFile(), Is.EqualTo(m_SavedJson));
        ProBuilderSettings.Delete<bool>(k_Key);
    }
}
