using System;
using NUnit.Framework;
using UnityEditor.ProBuilder;
using UnityEditor.ProBuilder.Actions;

public class VirtualPlayerWindowActionsTests
{
    static readonly Type[] k_WindowActions =
    {
        typeof(OpenMaterialEditor),
        typeof(OpenUVEditor),
        typeof(OpenVertexColorEditor),
        typeof(OpenSmoothingEditor),
        typeof(OpenVertexPositionEditor)
    };

    // Create the actions directly: OpenVertexPositionEditor is not in EditorToolbarLoader's list, and the enabled
    // state does not depend on registration.
    static MenuAction GetAction(Type type)
    {
        return (MenuAction)Activator.CreateInstance(type);
    }

    [TearDown]
    public void TearDown()
    {
        MultiplayerPlayModeUtility.isMainEditorOverride = null;
    }

    [Test]
    public void WindowAction_EnabledState_MatchesMainEditorState(
        [ValueSource(nameof(k_WindowActions))] Type actionType,
        [Values(true, false)] bool isMainEditor)
    {
        var action = GetAction(actionType);
        MultiplayerPlayModeUtility.isMainEditorOverride = isMainEditor;
        Assert.That(action.enabled, Is.EqualTo(isMainEditor));
    }
}
