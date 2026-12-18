using System;
using System.IO;
using UnityEditor.SettingsManagement;
using UnityEngine.ProBuilder;

namespace UnityEditor.ProBuilder
{
    static class ProBuilderSettings
    {
        const string k_PackageName = "com.unity.probuilder";
        internal const string k_DeprecatedSettingsPath = "ProjectSettings/ProBuilderSettings.json";
        static Settings s_Instance;

        [InitializeOnLoadMethod]
        static void SaveSettingsOnExit()
        {
            EditorApplication.quitting += Save;
        }

        internal static Settings instance
        {
            get
            {
                if (s_Instance == null)
                {
                    s_Instance = CreateSettings();
                    s_Instance.afterSettingsSaved += RaiseAfterSettingsSaved;
                }

                return s_Instance;
            }
        }

        internal static Settings CreateSettings()
        {
            if (!MultiplayerPlayModeUtility.isMainEditor)
                return CreateVirtualPlayerSettings();

            CheckForOldSettings();
            return new Settings(k_PackageName);
        }

        // A Multiplayer Play Mode Virtual Player shares the main Editor's ProjectSettings, read-only. Load the project
        // settings as usual but never write them back, otherwise every assembly reload and every setting change logs
        // "Could not save package settings". The repository must stay a PackageSettingsRepository (a sealed type),
        // because Settings looks up the project repository by that type. So instead of wrapping it, drop its automatic
        // saves here; Save and Pref<T>.SetValue skip the explicit ones but still raise afterSettingsSaved.
        static Settings CreateVirtualPlayerSettings()
        {
            var projectSettings = new PackageSettingsRepository(k_PackageName, "Settings");
            AssemblyReloadEvents.beforeAssemblyReload -= projectSettings.Save;
            EditorApplication.quitting -= projectSettings.Save;

            return new Settings(new ISettingsRepository[]
            {
                projectSettings,
                new UserSettingsRepository()
            });
        }

        /// <summary>
        /// True when settings changes may be written to disk: false in a Multiplayer Play Mode Virtual Player.
        /// </summary>
        internal static bool canSave => MultiplayerPlayModeUtility.isMainEditor;

        /// <summary>
        /// Raised after ProBuilder settings are saved. Subscribe here instead of to instance.afterSettingsSaved: in a
        /// Multiplayer Play Mode Virtual Player nothing is written, but this event is still raised so that
        /// listeners pick up changed values.
        /// </summary>
        internal static event Action afterSettingsSaved;

        static void RaiseAfterSettingsSaved()
        {
            afterSettingsSaved?.Invoke();
        }

        public static void Save()
        {
            if (canSave)
                instance.Save(); // Raises afterSettingsSaved through the instance event.
            else
                RaiseAfterSettingsSaved();
        }

        public static void Set<T>(string key, T value, SettingsScope scope = SettingsScope.Project)
        {
            instance.Set<T>(key, value, scope);
        }

        public static T Get<T>(string key, SettingsScope scope = SettingsScope.Project, T fallback = default(T))
        {
            return instance.Get<T>(key, scope, fallback);
        }

        public static bool ContainsKey<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            return instance.ContainsKey<T>(key, scope);
        }

        public static void Delete<T>(string key, SettingsScope scope = SettingsScope.Project)
        {
            instance.DeleteKey<T>(key, scope);
        }

        static void CheckForOldSettings()
        {
            var newSettingsPath = PackageSettingsRepository.GetSettingsPath(k_PackageName);

            // Do not overwrite new settings if they exist. VCS can restore old settings file after a successful upgrade,
            // which will already be in use. In that case, just leave the old settings alone.
            if (!File.Exists(newSettingsPath) && File.Exists(k_DeprecatedSettingsPath))
            {
                try
                {
                    var directory = Path.GetDirectoryName(newSettingsPath);

                    if(!Directory.Exists(directory))
                        Directory.CreateDirectory(Path.GetDirectoryName(newSettingsPath));

                    File.Move(k_DeprecatedSettingsPath, newSettingsPath);
                }
                catch (System.Exception e)
                {
                    Log.Info("Failed moving ProBuilder settings file to new path.\n{0}", e.ToString());
                }
            }
        }
    }
}
