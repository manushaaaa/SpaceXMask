using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Opens the lesson scene when the project is launched without a last-opened scene
/// (for example after extracting the project archive on a fresh machine).
/// Runs at most once per Editor session.
/// </summary>
[InitializeOnLoad]
public static class OpenProjectScene
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SessionKey = "SpaceXMask.LessonSceneOpened";

    static OpenProjectScene()
    {
        if (SessionState.GetBool(SessionKey, false))
            return;

        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += TryOpenScene;
    }

    private static void TryOpenScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && !string.IsNullOrEmpty(active.path))
            return;

        if (!File.Exists(ScenePath))
            return;

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }
}
