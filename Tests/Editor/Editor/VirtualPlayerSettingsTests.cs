using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ProBuilder;
using UnityEditor.SettingsManagement;

public class VirtualPlayerSettingsTests
{
    const string k_Key = "tests.virtualPlayerSettings";

    Settings m_Settings;
    string m_Path;
    string m_SavedJson;
    int m_AfterSavedCount;

    [SetUp]
    public void SetUp()
    {
        // Create the shared instance as a main Editor instance before switching to Virtual Player mode, so the tests
        // never leave a Virtual Player instance behind for the rest of the session.
        Assume.That(ProBuilderSettings.instance, Is.Not.Null);

        MultiplayerPlayModeUtility.isMainEditorOverride = false;
        m_Settings = ProBuilderSettings.CreateSettings();
        m_Path = m_Settings.GetRepository(SettingsScope.Project).path;
        m_SavedJson = ReadSettingsFile();
        m_AfterSavedCount = 0;
        ProBuilderSettings.afterSettingsSaved += OnAfterSettingsSaved;
    }

    [TearDown]
    public void TearDown()
    {
        ProBuilderSettings.afterSettingsSaved -= OnAfterSettingsSaved;
        MultiplayerPlayModeUtility.isMainEditorOverride = null;
        ProBuilderSettings.Delete<bool>(k_Key);
    }

    void OnAfterSettingsSaved()
    {
        m_AfterSavedCount++;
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
    }

    static IEnumerable SaveActions()
    {
        yield return new TestCaseData((Action)(() => new Pref<bool>(k_Key, false).SetValue(true, true)))
            .SetName("VirtualPlayerSettings_PrefSetValueWithSave_KeepsValueWithoutWritingFile");
        yield return new TestCaseData((Action)(() =>
            {
                ProBuilderSettings.Set(k_Key, true);
                ProBuilderSettings.Save();
            }))
            .SetName("VirtualPlayerSettings_Save_KeepsValueWithoutWritingFile");
    }

    [TestCaseSource(nameof(SaveActions))]
    public void VirtualPlayerSettings_SaveAction_KeepsValueWithoutWritingFile(Action save)
    {
        save();

        Assert.That(ProBuilderSettings.Get(k_Key, SettingsScope.Project, false), Is.True);
        Assert.That(ReadSettingsFile(), Is.EqualTo(m_SavedJson));
        Assert.That(m_AfterSavedCount, Is.EqualTo(1), "afterSettingsSaved must still be raised in a Virtual Player.");
    }
}
