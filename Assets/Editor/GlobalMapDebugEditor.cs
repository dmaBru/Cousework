using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GlobalMapView))]
public class GlobalMapViewEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GlobalMapView mapView = (GlobalMapView)target;

        EditorGUILayout.Space(10);
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Инструменты тестирования карты", EditorStyles.boldLabel);

        Color prevColor = GUI.backgroundColor;
        GUI.backgroundColor = mapView.skipBattleNodesExceptBoss
            ? new Color(0.45f, 0.95f, 0.55f)
            : new Color(0.85f, 0.85f, 0.85f);

        string toggleLabel = mapView.skipBattleNodesExceptBoss
            ? "Пропуск узлов битвы (кроме Босса): ВКЛ"
            : "Пропуск узлов битвы (кроме Босса): ВЫКЛ";

        if (GUILayout.Button(toggleLabel, GUILayout.Height(30)))
        {
            Undo.RecordObject(mapView, "Toggle Skip Battle Nodes Except Boss");
            mapView.ToggleSkipBattleNodesExceptBoss();
            EditorUtility.SetDirty(mapView);
        }

        GUI.backgroundColor = new Color(0.75f, 0.55f, 1f);
        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button("Пропустить все узлы битвы до Босса (сейчас)", GUILayout.Height(32)))
        {
            mapView.SkipAllBattleNodesToBoss();
        }
        GUI.enabled = true;
        GUI.backgroundColor = prevColor;

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Кнопка мгновенного перехода к Боссу активна в Play Mode. Переключатель выше можно включить заранее или во время игры.", MessageType.Info);
        }

        EditorGUILayout.EndVertical();
    }
}

[CustomEditor(typeof(MapNodeUI))]
public class MapNodeUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        MapNodeUI nodeUI = (MapNodeUI)target;
        GlobalMapView mapView = GlobalMapView.Instance != null
            ? GlobalMapView.Instance
            : Object.FindAnyObjectByType<GlobalMapView>();

        EditorGUILayout.Space(8);
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Быстрый тест (пропуск битв)", EditorStyles.boldLabel);

        bool currentState = nodeUI.skipBattleNodes || (mapView != null && mapView.skipBattleNodesExceptBoss);
        Color prevColor = GUI.backgroundColor;
        GUI.backgroundColor = currentState
            ? new Color(0.45f, 0.95f, 0.55f)
            : new Color(0.85f, 0.85f, 0.85f);

        string label = currentState
            ? "Пропуск всех битв кроме Босса: ВКЛ"
            : "Пропуск всех битв кроме Босса: ВЫКЛ";

        if (GUILayout.Button(label, GUILayout.Height(28)))
        {
            bool nextState = !currentState;
            Undo.RecordObject(nodeUI, "Toggle Skip Battles Except Boss");
            nodeUI.skipBattleNodes = nextState;
            EditorUtility.SetDirty(nodeUI);

            if (mapView != null)
            {
                Undo.RecordObject(mapView, "Toggle Skip Battles Except Boss");
                mapView.skipBattleNodesExceptBoss = nextState;
                EditorUtility.SetDirty(mapView);
            }
        }
        GUI.backgroundColor = prevColor;

        if (mapView != null && Application.isPlaying)
        {
            if (GUILayout.Button("Пропустить все узлы до Босса (сейчас)", GUILayout.Height(28)))
            {
                mapView.SkipAllBattleNodesToBoss();
            }
        }

        EditorGUILayout.EndVertical();
    }
}
