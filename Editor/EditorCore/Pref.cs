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

        // These hide UserSetting<T>.SetValue (new, not override: the base method is not virtual). They only run when
        // the call is statically typed as Pref<T>. A caller holding a UserSetting<T> or IUserSetting reference calls
        // the base method and saves even in a Virtual Player, so keep ProBuilder settings typed as Pref<T>.
        public new void SetValue(T value, bool saveProjectSettingsImmediately = false)
        {
            if (saveProjectSettingsImmediately && !ProBuilderSettings.canSave)
            {
                base.SetValue(value, false);
                ProBuilderSettings.Save();
            }
            else
                base.SetValue(value, saveProjectSettingsImmediately);
        }

        public new void SetValue(object value, bool saveProjectSettingsImmediately = false)
        {
            SetValue((T)value, saveProjectSettingsImmediately);
        }

        public static implicit operator T(Pref<T> pref)
        {
            return pref.value;
        }
    }
}
