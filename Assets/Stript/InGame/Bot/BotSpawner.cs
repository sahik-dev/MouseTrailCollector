using System.Collections;
using UnityEngine;

// 一次只有一隻機器人，倒下後在隨機位置重生下一隻
// 掛在場景裡的空物件上，物件的位置就是生成範圍的中心
// 每生成一隻就是新的一回合 : 先取出這回合的條件 (SessionPlan) 套到輔助、感知器、武器，再通知記錄器
// 執行順序 50 : 第一隻在 Start() 生成，要排在其他腳本的 Start() 之後
[DefaultExecutionOrder(50)]
public class BotSpawner : MonoBehaviour
{
    [Header("參照")]
    [Tooltip("機器人 prefab (要有 BotBrain、BotHealth)")]
    public BotBrain botPrefab;

    [Tooltip("玩家 (機器人會面向它)")]
    public Transform player;

    [Header("生成範圍")]
    [Tooltip("以這個物件為中心的半徑 (m)，要比場地小，避免生成在牆裡")]
    public float spawnRadius = 15f;

    [Tooltip("離玩家的最小距離 (m)")]
    public float minDistanceFromPlayer = 8f;

    [Header("重生")]
    [Tooltip("倒下後多久生成下一隻 (秒)")]
    public float respawnDelay = 1.5f;

    // 目前活著的機器人，倒下到重生之間是 null (給方位指示等 UI 用)
    public BotHealth CurrentBot { get; private set; }

    // 這一回合的條件 (記錄器寫進 config 用)
    public SessionPlan.RoundCondition CurrentCondition { get; private set; }

    // 新的一隻生成時通知 (記錄器用來開始一回合)
    public event System.Action<BotHealth> BotSpawned;

    private GameSettings settings;
    private AimAssist aimAssist;
    private EnemyPerceptor perceptor;
    private PlayerLook playerLook;
    private WeaponLoadout loadout;

    void Start()
    {
        settings = GameSettings.Load();

        // 拖進來的是 prefab 檔案本身 (不在場景裡) 或沒拖 : 改用場景裡的玩家 (只有玩家身上有 PlayerLook)
        if (player == null || !player.gameObject.scene.IsValid())
        {
            PlayerLook look = FindAnyObjectByType<PlayerLook>();
            player = look != null ? look.transform.root : null;
        }

        // 每回合要套條件的腳本 (player 可能只是 PlayerRig 底下的子物件，所以從整個場景找)
        aimAssist = FindAnyObjectByType<AimAssist>();
        perceptor = FindAnyObjectByType<EnemyPerceptor>();
        playerLook = FindAnyObjectByType<PlayerLook>();
        loadout = FindAnyObjectByType<WeaponLoadout>();

        // 條件套不上去，config 的標籤就會跟實際不符，所以寧可不生成
        if (aimAssist == null || perceptor == null || playerLook == null || loadout == null)
        {
            Debug.LogError("BotSpawner : 場景裡缺少 AimAssist / EnemyPerceptor / PlayerLook / WeaponLoadout，無法套用回合條件");
            return;
        }

        Spawn();
    }

    // 給其他腳本找場景裡的 BotSpawner : 沒拖、或拖進來的是 prefab 檔案本身 (不在場景裡) 都改用場景裡的那一個
    // prefab 存不住場景物件的參照，而且 Inspector 很容易不小心拖到 Project 視窗裡的 prefab
    public static BotSpawner FindInScene(BotSpawner assigned)
    {
        if (assigned != null && assigned.gameObject.scene.IsValid()) return assigned;
        return FindAnyObjectByType<BotSpawner>();
    }

    void Spawn()
    {
        if (botPrefab == null) return;

        // 熱身剛做完 : 平均 FPS 太低就先提示，按「繼續」才生成第一個正式回合 (只檢查一次)
        if (SessionPlan.NeedsFpsCheck(settings))
        {
            SessionPlan.MarkFpsChecked();
            float fps = SessionPlan.WarmupFps;
            Debug.Log($"BotSpawner : 熱身平均 FPS = {fps:F1}");
            if (fps >= 0f && fps < SessionPlan.FpsWarnThreshold)
            {
                FpsWarning warning = FpsWarning.FindInScene();
                if (warning != null && warning.Show(fps, () => StartCoroutine(SpawnWhenUnpaused())))
                {
                    return;
                }
                Debug.LogWarning("BotSpawner : 場景裡沒有可用的 FpsWarning (或 PauseMenu)，不提示直接繼續");
            }
        }

        // 自動配置做完全部回合就不再生成 (RoundProgressHUD 會提示關閉遊戲)
        if (!SessionPlan.TryGetCurrent(settings, out SessionPlan.RoundCondition c)) return;
        CurrentCondition = c;

        // 這一回合的種子 : 生成點與機器人動作都用全域亂數
        Random.InitState(c.roundSeed);

        BotBrain bot = Instantiate(botPrefab, PickSpawnPoint(), Quaternion.identity);
        bot.target = player;
        bot.areaCenter = transform.position;
        bot.areaRadius = spawnRadius;

        // 套用條件並清掉上一回合的殘留，要在通知記錄器之前
        aimAssist.Apply(c);
        perceptor.Apply(c);
        playerLook.ClearAssistDelta();
        loadout.SetRecoilSeed(c.roundSeed);

        if (bot.TryGetComponent(out BotHealth health))
        {
            health.Died += OnBotDied;
            CurrentBot = health;
            BotSpawned?.Invoke(health);
        }
    }

    void OnBotDied(BotHealth bot)
    {
        bot.Died -= OnBotDied;
        CurrentBot = null;
        StartCoroutine(RespawnAfterDelay());
    }

    IEnumerator RespawnAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);
        Spawn();
    }

    // 提示關掉後，等到「這一幀不是暫停」才生成 : 不然新回合的第一幀會被記成回合內的暫停
    IEnumerator SpawnWhenUnpaused()
    {
        yield return null;
        yield return new WaitUntil(() => !PauseMenu.IsPaused);
        Spawn();
    }

    // 在範圍內隨機選點 : 要離玩家夠遠，而且不能卡在障礙物或牆裡 ; 試很多次都不行就用最後一次的結果
    Vector3 PickSpawnPoint()
    {
        Vector3 point = transform.position;

        for (int i = 0; i < 50; i++)
        {
            Vector2 offset = Random.insideUnitCircle * spawnRadius;
            point = transform.position + new Vector3(offset.x, 0f, offset.y);

            bool farEnough = player == null || Vector3.Distance(point, player.position) >= minDistanceFromPlayer;
            if (farEnough && IsSpaceFree(point))
            {
                break;
            }
        }

        return point;
    }

    // 用一個跟機器人差不多大的膠囊檢查這個位置有沒有東西 ; 底部抬高一點，不去碰到地板
    bool IsSpaceFree(Vector3 feet)
    {
        const float radius = 0.4f;
        Vector3 bottom = feet + Vector3.up * (radius + 0.1f);
        Vector3 top = feet + Vector3.up * (1.8f - radius);
        return !Physics.CheckCapsule(bottom, top, radius, ~0, QueryTriggerInteraction.Ignore);
    }

    // 在 Scene 視窗畫出生成範圍，方便調整
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, spawnRadius);
    }
}
