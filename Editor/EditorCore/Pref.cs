using UnityEditor.SettingsManagement;

namespace UnityEditor.ProBuilder
{
    sealed class Pref<T> : UserSetting<T>
    {
        public Pref(string key, T value, SettingsScope scope = SettingsScope.Project)
            : base(ProBuilderSettings.instance, key, value, scope)
        {}

        public Pref(Settings settings, string key, T value, SettingsScope scope = SettingsScope.Project)
            : base(settings, key, value, scope) {}

        // Hides UserSetting<T>.SetValue so that a Virtual Player keeps the value in memory without saving it.
        // See ProBuilderSettings.CreateVirtualPlayerSettings.
        public new void SetValue(T value, bool saveProjectSettingsImmediately = false)
        {
            base.SetValue(value, saveProjectSettingsImmediately && ProBuilderSettings.canSave);
        }

        public new void SetValue(object value, bool saveProjectSettingsImmediately = false)
        {
            base.SetValue(value, saveProjectSettingsImmediately && ProBuilderSettings.canSave);
        }

        public static implicit operator T(Pref<T> pref)
        {
            return pref.value;
        }
    }
}
