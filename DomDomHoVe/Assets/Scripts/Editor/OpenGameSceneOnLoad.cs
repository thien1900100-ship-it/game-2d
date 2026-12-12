using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DomDom.EditorTools
{
    /// <summary>
    /// Mở project mà editor đang ở scene trống ("Untitled") thì tự mở scene game,
    /// để bấm Play là chơi được ngay. Chỉ chạy một lần mỗi lần mở editor, không chạy trong batchmode.
    /// </summary>
    [InitializeOnLoad]
    static class OpenGameSceneOnLoad
    {
        const string SessionKey = "DomDom.OpenGameSceneOnLoad.Done";

        static OpenGameSceneOnLoad()
        {
            if (Application.isBatchMode || SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += OpenIfEmpty;
        }

        static void OpenIfEmpty()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var active = SceneManager.GetActiveScene();
            bool onlyUntitledScene = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(active.path);
            if (!onlyUntitledScene) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameBuilder.ScenePath) == null) return;
            // Scene trống có thay đổi chưa lưu: hỏi người dùng trước, bấm Cancel thì giữ nguyên.
            if (active.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EditorSceneManager.OpenScene(GameBuilder.ScenePath, OpenSceneMode.Single);
            Debug.Log("[DomDom] Đã mở scene " + GameBuilder.ScenePath + " – bấm nút Play (▶) để chơi.");
        }
    }
}
