using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace ChickenShooter.Editor
{
    // Unity 6 can store an active profile's Player Settings separately from the project defaults.
    // Use the same settings targets as Unity's Input System editor integration.
    internal static class ProjectInputBackend
    {
        const int NewInputOnly = 1;
        const string Error = "Set Edit > Project Settings > Player > Other Settings > Active Input Handling to Input System Package (New) and restart Unity.";

        static PlayerSettings Global =>
            typeof(BuildProfile).GetField("s_GlobalPlayerSettings", BindingFlags.NonPublic | BindingFlags.Static)
                ?.GetValue(null) as PlayerSettings;
        static PlayerSettings ActiveOverride
        {
            get
            {
                var profile = BuildProfile.GetActiveBuildProfile();
                return profile ? typeof(BuildProfile).GetField("m_PlayerSettings", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.GetValue(profile) as PlayerSettings : null;
            }
        }

        static SerializedProperty Backend(PlayerSettings settings)
        {
            if (!settings) throw new InvalidOperationException(Error);
            return new SerializedObject(settings).FindProperty("activeInputHandler")
                ?? throw new InvalidOperationException(Error);
        }

        internal static void Enforce()
        {
            var global = Global;
            var active = ActiveOverride;
            bool changed = SetNewOnly(Backend(global));
            if (active && active != global) changed |= SetNewOnly(Backend(active));
            if (changed)
            {
                AssetDatabase.SaveAssets();
                Debug.LogWarning("Chicken Shooter switched Active Input Handling to Input System Package (New). Restart Unity once before Play or validation.");
            }
        }

        static bool SetNewOnly(SerializedProperty setting)
        {
            if (setting.intValue == NewInputOnly) return false;
            setting.intValue = NewInputOnly;
            setting.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        internal static void Validate()
        {
            var global = Global;
            var active = ActiveOverride;
            if (Backend(global).intValue != NewInputOnly ||
                (active && Backend(active).intValue != NewInputOnly))
                throw new InvalidOperationException(Error);
#if !ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
            throw new InvalidOperationException("Unity has not loaded the New Input System as the only backend. " + Error);
#endif
        }
    }
}
