using System;
using UnityEditor;
using UnityEditor.SettingsManagement;

namespace UnityEditor.ProBuilder
{
    static class ProBuilderSettingsProvider
    {
        const string k_PreferencesPath = "Preferences/ProBuilder";

        [SettingsProvider]
        static SettingsProvider CreateSettingsProvider()
        {
            ProBuilderSettings.afterSettingsSaved += () =>
            {
                if(ProBuilderEditor.instance != null)
                    ProBuilderEditor.ReloadSettings();
                Experimental.AfterSettingsSaved();
            };

            // UserSettingsProvider saves the settings instance directly on every change, which bypasses
            // ProBuilderSettings.Save. A Multiplayer Play Mode Virtual Player can't save them, so it gets no page.
            if (!MultiplayerPlayModeUtility.isMainEditor)
                return null;

            return new UserSettingsProvider(k_PreferencesPath,
                ProBuilderSettings.instance,
                new[] { typeof(ProBuilderSettingsProvider).Assembly });
        }
    }
}
