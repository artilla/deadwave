using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ARFPS
{
    [CustomEditor(typeof(WaveSpawner))]
    [CanEditMultipleObjects]
    public class WaveManagerEditor : Editor
    {
        // Methods
        public override void OnInspectorGUI()
        {
            // Get the manager
            WaveSpawner manager = target as WaveSpawner;

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("startWavesOnStart"));

            EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnOnGround"));

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("FieldMode"), true);
            {
                // Show the continuos options for the controller
                if ( manager.FieldMode == SpawnField.Mode.Point )
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("spawnFields"), true);
                }

                //// Show the preset options for the controller
                //if (manager.FieldMode == SpawnManager.SpawnFieldMode.Area )
                //{
                //    EditorGUILayout.PropertyField(serializedObject.FindProperty("waves"), true);
                //}
            }

            EditorGUILayout.Space();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("waves"), true);

            serializedObject.ApplyModifiedProperties();
        }
    }
}
