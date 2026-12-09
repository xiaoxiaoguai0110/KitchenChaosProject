using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Loader
{
    public enum Scene
    {
        GameMenuScene,
        LoadingScene,
        GameScene
    }

    private static Scene targetScene;

    public static void Load(Scene target)
    {
        Time.timeScale = 1;
        if (target == Scene.GameMenuScene && LanRoomSession.Current != null)
            LanRoomSession.Current.Leave(false);
        if (target == Scene.GameMenuScene
            && NetworkManager.Singleton != null
            && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        targetScene = target;
        SceneManager.LoadScene((int)Scene.LoadingScene);
    }

    /// <summary>
    /// 联机模式下由房主（Server）调用，通知所有已连接客户端同步切换到目标场景。
    /// </summary>
    public static void LoadNetwork(Scene target)
    {
        Time.timeScale = 1;
        targetScene = target;

        if (NetworkManager.Singleton != null
            && NetworkManager.Singleton.IsServer
            && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(target.ToString(), LoadSceneMode.Single);
            return;
        }

        SceneManager.LoadScene((int)Scene.LoadingScene);
    }

    public static void LoadBack()
    {
        // LoadBack 也可能被其他脚本直接调用，因此不能只依赖 Load() 恢复时间。
        Time.timeScale = 1;
        SceneManager.LoadScene((int)targetScene);
    }

}
