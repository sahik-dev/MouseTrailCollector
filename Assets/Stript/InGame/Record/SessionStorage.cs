using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// 這次執行遊戲的資料夾與回合編號 ; 關遊戲時把資料打包成 zip 放到桌面
// 跨場景共用 (回主畫面調參數再回來，回合編號會接著往下)
// 上次如果當機 (沒有正常關遊戲)，那次的回合會在這次關遊戲時一起打包進 recovered/ 資料夾
public static class SessionStorage
{
    // 打包過的資料夾會放這個檔案，下次就不會再包一次
    private const string PackedMarker = "packed.txt";

    private static string folder;
    private static string startStamp;
    private static int nextRoundIndex;

    // 這次執行的開始時間 (資料夾與 zip 的名稱，也是 config 的 sessionId)
    public static string StartStamp => startStamp;

    // 這次執行已存的回合數 (給 StartUI 顯示，方便貢獻者平衡無輔助 / 有輔助)
    public static int NoAssistRounds { get; private set; }
    public static int AssistRounds { get; private set; }

    // 上次沒打包、這次關遊戲時會一起打包的回合數
    public static int RecoveredRounds { get; private set; }

    private static List<string> recoveredFolders = new List<string>();

    private static string Root => Path.Combine(Application.persistentDataPath, "Sessions");

    // 第一次用到時才建立 : persistentDataPath/Sessions/<開始時間>/
    public static string Folder
    {
        get
        {
            if (folder == null)
            {
                folder = Path.Combine(Root, startStamp);
                Directory.CreateDirectory(folder);
            }
            return folder;
        }
    }

    public static int TakeRoundIndex() => nextRoundIndex++;

    public static void MarkRoundSaved(int assistMode)
    {
        if (assistMode == 0) NoAssistRounds++;
        else AssistRounds++;
    }

    // 每次進入 Play 都重設 (編輯器關掉 Domain Reload 時，static 不會自動清空)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        folder = null;
        startStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        nextRoundIndex = 0;
        NoAssistRounds = 0;
        AssistRounds = 0;
        FindUnpackedSessions();

        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    // 找出之前沒打包的資料夾 (當機或被強制關閉) : 有完成的回合、而且沒有打包記號
    static void FindUnpackedSessions()
    {
        recoveredFolders = new List<string>();
        RecoveredRounds = 0;
        if (!Directory.Exists(Root)) return;

        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        foreach (string dir in Directory.GetDirectories(Root))
        {
            if (File.Exists(Path.Combine(dir, PackedMarker))) continue;

            // 舊版本打包過的資料夾沒有記號 : 桌面上已經有同一個時間的 zip 就當作打包過了
            string stamp = Path.GetFileName(dir);
            if (Directory.GetFiles(desktop, $"MouseTrail_*_{stamp}.zip").Length > 0) continue;

            int rounds = Directory.GetFiles(dir, "config_*.json").Length;
            if (rounds == 0) continue;

            recoveredFolders.Add(dir);
            RecoveredRounds += rounds;
        }
    }

    // 關遊戲 (或編輯器停止 Play) 時 : 這次或上次有完成的回合才打包
    static void OnQuitting()
    {
        int thisRounds = NoAssistRounds + AssistRounds;
        if (thisRounds == 0 && recoveredFolders.Count == 0) return;

        string id = SafeFileName(GameSettings.Load().contributorID);
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string zipPath = Path.Combine(desktop, $"MouseTrail_{id}_{startStamp}.zip");

        try
        {
            if (File.Exists(zipPath)) File.Delete(zipPath);
            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                // README 放在最外層
                ZipArchiveEntry readme = zip.CreateEntry("README.md");
                using (StreamWriter w = new StreamWriter(readme.Open())) w.Write(DatasetReadme.Text);

                // 這次的回合放在最外層
                if (thisRounds > 0) AddFolder(zip, folder, "");

                // 上次沒打包的回合放在 recovered/<那次的開始時間>/ (時間軸各自獨立，所以分開放)
                foreach (string dir in recoveredFolders)
                {
                    AddFolder(zip, dir, $"recovered/{Path.GetFileName(dir)}/");
                }
            }

            // 打包成功才放記號
            if (thisRounds > 0) File.WriteAllText(Path.Combine(folder, PackedMarker), zipPath);
            foreach (string dir in recoveredFolders) File.WriteAllText(Path.Combine(dir, PackedMarker), zipPath);

            Debug.Log($"資料已打包到 : {zipPath} (這次 {thisRounds} 回合，上次未打包 {RecoveredRounds} 回合)");
        }
        catch (Exception e)
        {
            Debug.LogError($"打包資料失敗，原始資料仍在 {Root} : {e.Message}");
        }
    }

    // 只放完成的檔案 (.tmp 是沒打完的回合，略過)
    static void AddFolder(ZipArchive zip, string dir, string prefix)
    {
        foreach (string file in Directory.GetFiles(dir))
        {
            string name = Path.GetFileName(file);
            if (name.EndsWith(".tmp") || name == PackedMarker || name == "README.md") continue;
            zip.CreateEntryFromFile(file, prefix + name);
        }
    }

    static string SafeFileName(string name)
    {
        if (string.IsNullOrEmpty(name)) return "Anonymous";
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }
}
