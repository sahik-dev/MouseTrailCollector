using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// 這次執行遊戲的資料夾與回合編號 ; 關遊戲時把整個資料夾打包成 zip 放到桌面
// 跨場景共用 (回主畫面調參數再回來，回合編號會接著往下)
public static class SessionStorage
{
    private static string folder;
    private static string startStamp;
    private static int nextRoundIndex;
    private static int savedRounds;

    // 第一次用到時才建立 : persistentDataPath/Sessions/<開始時間>/
    public static string Folder
    {
        get
        {
            if (folder == null)
            {
                startStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                folder = Path.Combine(Application.persistentDataPath, "Sessions", startStamp);
                Directory.CreateDirectory(folder);
            }
            return folder;
        }
    }

    public static int TakeRoundIndex() => nextRoundIndex++;

    public static void MarkRoundSaved() => savedRounds++;

    // 每次進入 Play 都重設 (編輯器關掉 Domain Reload 時，static 不會自動清空)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        folder = null;
        nextRoundIndex = 0;
        savedRounds = 0;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    // 關遊戲 (或編輯器停止 Play) 時 : 有完成的回合才打包
    static void OnQuitting()
    {
        if (folder == null || savedRounds == 0) return;

        try
        {
            File.WriteAllText(Path.Combine(folder, "README.md"), DatasetReadme.Text);

            string id = SafeFileName(GameSettings.Load().contributorID);
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string zipPath = Path.Combine(desktop, $"MouseTrail_{id}_{startStamp}.zip");

            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(folder, zipPath);
            Debug.Log($"資料已打包到 : {zipPath} (原始資料保留在 {folder})");
        }
        catch (Exception e)
        {
            Debug.LogError($"打包資料失敗，原始資料仍在 {folder} : {e.Message}");
        }
    }

    static string SafeFileName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "Anonymous";
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }
}
