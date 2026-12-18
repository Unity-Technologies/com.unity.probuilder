using System;
using System.Linq;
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

    static MenuAction GetAction(Type type)
    {
        var action = EditorToolbarLoader.GetActions().FirstOrDefault(x => x.GetType() == type);
        Assert.That(action, Is.Not.Null, $"{type.Name} is not registered in the ProBuilder toolbar.");
        return action;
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
