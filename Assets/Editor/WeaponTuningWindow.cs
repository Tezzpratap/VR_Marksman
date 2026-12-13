using UnityEditor;
using UnityEngine;

namespace VRMarksman.Editor
{
    public sealed class WeaponTuningWindow : EditorWindow
    {
        private WeaponDefinition weapon;

        [MenuItem("VR Marksman/Weapon Tuning Window")]
        private static void Open() => GetWindow<WeaponTuningWindow>("Weapon Tuning").Show();

        private void OnGUI()
        {
            weapon = (WeaponDefinition)EditorGUILayout.ObjectField("Weapon", weapon, typeof(WeaponDefinition), false);
            if (weapon == null)
            {
                EditorGUILayout.HelpBox("Select a Weapon Definition asset.", MessageType.Info);
                return;
            }

            SerializedObject serialized = new SerializedObject(weapon);
            SerializedProperty settings = serialized.FindProperty("settings");
            if (settings != null)
            {
                serialized.Update();
                EditorGUILayout.PropertyField(serialized.FindProperty("weaponName"));
                EditorGUILayout.PropertyField(settings, true);
                serialized.ApplyModifiedProperties();
            }

            if (GUILayout.Button("Live Preview Recoil"))
            {
                float recoil = weapon.settings.recoil;
                float mass = Mathf.Max(0.1f, weapon.settings.mass);
                Debug.Log($"Preview recoil impulse: {recoil / mass:F2} units");
            }
        }

        private void OnInspectorUpdate() => Repaint();
    }
}
