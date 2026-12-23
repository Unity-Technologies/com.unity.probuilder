using System;

namespace UnityEditor.ProBuilder
{
    /// <summary>
    /// Queries Multiplayer Play Mode state. Virtual Players have a read-only AssetDatabase and ProjectSettings,
    /// so ProBuilder must not open windows that create assets, or save its settings, there.
    /// </summary>
    static class MultiplayerPlayModeUtility
    {
        // Multiplayer Play Mode launches each Virtual Player with this argument, and uses it to detect clones.
        const string k_VirtualPlayerArgument = "--virtual-project-clone";

        // Test hook. When set, replaces the value read from the command line.
        internal static bool? isMainEditorOverride;

        static bool? s_IsMainEditor;

        /// <summary>
        /// True in the main Editor, and whenever Multiplayer Play Mode is not used.
        /// False in a Multiplayer Play Mode Virtual Player.
        /// </summary>
        /// <remarks>
        /// Reads the command line instead of calling Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor. That API
        /// throws a NullReferenceException while Multiplayer Play Mode is initializing, and ProBuilder reads this
        /// value from static initializers during domain reload.
        /// </remarks>
        public static bool isMainEditor
        {
            get
            {
                if (isMainEditorOverride.HasValue)
                    return isMainEditorOverride.Value;

                if (!s_IsMainEditor.HasValue)
                    s_IsMainEditor = Array.IndexOf(Environment.GetCommandLineArgs(), k_VirtualPlayerArgument) < 0;

                return s_IsMainEditor.Value;
            }
        }
    }
}
