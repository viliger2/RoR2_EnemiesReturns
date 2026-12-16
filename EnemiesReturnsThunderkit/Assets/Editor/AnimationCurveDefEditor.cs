using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using EnemiesReturns.EditorHelpers;

[CustomEditor(typeof(AnimationCurveDef))]
public class AnimationCurveDefEditor : Editor
{
    // Editor-only, not serialized to the asset.
    // Persist across selections/domain reload via SessionState.
    private float Duration
    {
        get => SessionState.GetFloat("AnimationCurveDef.Duration", 1f);
        set => SessionState.SetFloat("AnimationCurveDef.Duration", value);
    }

    public override void OnInspectorGUI()
    {
        var data = (AnimationCurveDef)target;

        // Draw the default inspector (curve, other fields).
        DrawDefaultInspector();

        EditorGUILayout.Space();

        Duration = EditorGUILayout.FloatField("Duration (editor only)", Duration);

        if (GUILayout.Button("Calculate Distance"))
        {
            CalculateDistance(data, Duration);
        }
    }

    private static void CalculateDistance(AnimationCurveDef data, float duration)
    {
        if (duration <= 0f) return;

        // Record for undo in case you modify the asset.
        Undo.RecordObject(data, "Do Stuff");

        float totalDistance = 0f;

        for(float i = 0; i < duration; i += 0.016f)
        {
            totalDistance += data.curve.Evaluate(i / duration);
        }

        UnityEngine.Debug.Log($"Distance for {data} is {totalDistance}");
    }
}