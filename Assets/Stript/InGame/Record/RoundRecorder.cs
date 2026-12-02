using System;
using System.IO;
using UnityEngine;
using CharacterMovement;

// 一隻機器人 = 一回合 : 生成時開始記錄，倒下時存成 config_N.json + mouse_N.csv + frames_N.csv + events_N.csv
// 打到一半離開場景的回合直接丟掉 ; 暫停期間不記錄 (回合照樣有效)
// 欄位說明見 Docs/Dataset.md
[DefaultExecutionOrder(100)] // 等視角、感知器、輔助都更新完才寫這一幀
public class RoundRecorder : MonoBehaviour
{
    [Header("參照")]
    [Tooltip("場景裡的 BotSpawner (沒拖會自動找)")]
    public BotSpawner spawner;
    public PlayerLook playerLook;
    public PlayerController playerController;
    public WeaponLoadout loadout;
    public EnemyPerceptor perceptor;
    public AimAssist aimAssist;

    [Header("開發用")]
    [Tooltip("測試模式預設不記錄，開發時勾起來可以在 Test 場景驗證")]
    public bool recordInTestMode = false;

    // 一回合進行中的資料 ; 沒有回合時是 null
    private class Round
    {
        public RoundConfig config;
        public BotHealth bot;
        public CsvWriter mouse;
        public CsvWriter frames;
        public CsvWriter events;
        public double pauseStart;
        public double lastFrameTime; // 最後寫進 frames 的那一幀的 t
        public bool finishing; // 機器人倒下了，等這一幀結束再存 (同一幀最後一發的命中也要記到)
    }

    private Round round;
    private bool active;
    private bool wasPaused;
    private bool wasReloading;
    private HitscanWeapon subscribedWeapon;

    void OnEnable()
    {
        GameSettings settings = GameSettings.Load();
        active = !settings.isTest || recordInTestMode;
        if (!active) return;

        // 沒拖、或拖到 prefab 檔案本身 : 自動找場景裡的 BotSpawner (新地圖不用再手動接)
        spawner = BotSpawner.FindInScene(spawner);
        if (spawner != null) spawner.BotSpawned += StartRound;
        if (playerController != null) playerController.StanceChanged += OnStanceChanged;

        // 機器人已經先生成了的話，直接從它開始
        if (spawner != null && spawner.CurrentBot != null) StartRound(spawner.CurrentBot);
    }

    void OnDisable()
    {
        if (spawner != null) spawner.BotSpawned -= StartRound;
        if (playerController != null) playerController.StanceChanged -= OnStanceChanged;
        SubscribeWeapon(null);

        // 離開場景或關遊戲 : 沒打完的回合不存
        DiscardRound();
    }

    // ===== 回合 =====

    void StartRound(BotHealth bot)
    {
        DiscardRound();

        int index = SessionStorage.TakeRoundIndex();
        string folder = SessionStorage.Folder;

        round = new Round
        {
            bot = bot,
            config = RoundConfig.Create(index, spawner.CurrentCondition), // 條件在生成時已經由 BotSpawner 套用
            mouse = new CsvWriter(Path.Combine(folder, $"mouse_{index}.csv"), "t,dx,dy,left,frame"),
            frames = new CsvWriter(Path.Combine(folder, $"frames_{index}.csv"), FrameHeader),
            events = new CsvWriter(Path.Combine(folder, $"events_{index}.csv"), "t,type,weapon,part,damage,bot_hp,ammo"),
        };

        if (perceptor != null && perceptor.viewCamera != null) round.config.cameraVerticalFov = perceptor.viewCamera.fieldOfView;

        bot.Died += OnBotDied;
        WriteEvent("round_start");

        // 回合開始時已經趴著，先補一筆，讓 events 裡的趴下都有開始和結束
        if (playerController != null && playerController.CurrentStance == PlayerStance.Prone) WriteEvent("prone_start");
    }

    // 趴下 (Z 切換) : 進入趴姿記 prone_start，離開趴姿 (站起或蹲起) 記 prone_end
    void OnStanceChanged(PlayerStance previous, PlayerStance current)
    {
        if (round == null) return;
        if (current == PlayerStance.Prone) WriteEvent("prone_start");
        else if (previous == PlayerStance.Prone) WriteEvent("prone_end");
    }

    void OnBotDied(BotHealth bot)
    {
        if (round == null || round.bot != bot) return;
        bot.Died -= OnBotDied;
        round.finishing = true; // kill 等到這一幀結束才寫，排在致命那一發的 hit 後面
    }

    void FinishRound()
    {
        WriteEvent("kill");
        RoundConfig c = round.config;
        c.endTime = Now;
        c.duration = c.endTime - c.startTime;
        c.mouseEvents = round.mouse.Rows;
        c.frames = round.frames.Rows;

        round.mouse.Commit();
        round.frames.Commit();
        round.events.Commit();
        File.WriteAllText(Path.Combine(SessionStorage.Folder, $"config_{c.roundIndex}.json"), JsonUtility.ToJson(c, true));

        SessionStorage.MarkRoundSaved(c.assistMode);
        if (c.isWarmup) SessionPlan.AddWarmupRound(c.frames, c.duration - c.pausedSeconds); // 熱身平均 FPS 用
        SessionPlan.MarkSaved(c.planIndex); // 存檔成功才前進到下一項
        Debug.Log($"第 {c.roundIndex} 回合已存檔 ({c.duration:F1} 秒，{c.mouseEvents} 筆滑鼠事件，{c.frames} 幀)");
        round = null;
    }

    void DiscardRound()
    {
        if (round == null) return;
        if (round.bot != null) round.bot.Died -= OnBotDied;
        round.mouse.Discard();
        round.frames.Discard();
        round.events.Discard();
        round = null;
    }

    // ===== 每一幀 =====

    void LateUpdate()
    {
        if (!active) return;

        HitscanWeapon weapon = loadout != null ? loadout.Current : null;
        if (weapon != subscribedWeapon) SubscribeWeapon(weapon);

        if (round == null) return;

        // 暫停 / 繼續
        bool paused = PauseMenu.IsPaused;
        if (paused != wasPaused)
        {
            wasPaused = paused;
            if (paused)
            {
                // 用真正開始暫停的時間 : 切出視窗時遊戲會停住，等切回來才跑到這裡
                // v1.2.0 : 按 Esc 的那一幀照常記錄 (暫停從下一幀才生效)，所以暫停的開始不能早於最後一幀，
                // 不然 pause 事件會排在已記錄的幀前面 ; 切出視窗發生在幀與幀之間，不受影響
                round.pauseStart = Math.Max(PauseMenu.PauseStartTime, round.lastFrameTime);
                WriteEvent("pause", null, -1f, round.pauseStart);
            }
            else
            {
                round.config.pausedSeconds += Now - round.pauseStart;
                WriteEvent("resume");
            }
        }

        // 換彈開始
        bool reloading = weapon != null && weapon.IsReloading;
        if (reloading && !wasReloading) WriteEvent("reload_start");
        wasReloading = reloading;

        if (!paused)
        {
            WriteMouseEvents();
            WriteFrame(weapon);
        }

        if (round.finishing) FinishRound();
    }

    const string FrameHeader =
        "t,dt,yaw,pitch,recoil_x,recoil_y,view_yaw,view_pitch," +
        "mouse_dx,mouse_dy,assist_dx,assist_dy," +
        "px,py,pz,vx,vy,vz,state," +
        "bx,by,bz,bvx,bvy,bvz,bot_hp," +
        "truth_detected,truth_visible,truth_err_x,truth_err_y,truth_screen_x,truth_screen_y," +
        "out_detected,out_err_x,out_err_y,out_age_ms,out_delay_ms," +
        "assist_engaged,assist_fov,ammo,reloading";

    void WriteFrame(HitscanWeapon weapon)
    {
        CsvWriter w = round.frames;
        round.lastFrameTime = Now;
        w.Add(round.lastFrameTime).Add(Time.unscaledDeltaTime);

        // 視角
        Vector2 recoil = playerLook != null ? playerLook.RecoilOffset : Vector2.zero;
        float yaw = playerLook != null ? playerLook.Yaw : 0f;
        float pitch = playerLook != null ? playerLook.Pitch : 0f;
        w.Add(yaw).Add(pitch).Add(recoil.x).Add(recoil.y).Add(yaw + recoil.x).Add(pitch + recoil.y);

        // 這一幀的輸入
        Vector2 mouse = playerLook != null ? playerLook.LastMouseDelta : Vector2.zero;
        Vector2 assist = playerLook != null ? playerLook.LastAssistDelta : Vector2.zero;
        w.Add(mouse.x).Add(mouse.y).Add(assist.x).Add(assist.y);

        // 玩家
        Vector3 p = playerController != null ? playerController.transform.position : Vector3.zero;
        Vector3 v = playerController != null && playerController.RigidBody != null ? playerController.RigidBody.linearVelocity : Vector3.zero;
        w.Add(p.x).Add(p.y).Add(p.z).Add(v.x).Add(v.y).Add(v.z).Add(StateName());

        // 機器人
        BotHealth bot = round.bot;
        Vector3 bp = bot != null ? bot.transform.position : Vector3.zero;
        Vector3 bv = bot != null && bot.TryGetComponent(out Rigidbody rb) ? rb.linearVelocity : Vector3.zero;
        w.Add(bp.x).Add(bp.y).Add(bp.z).Add(bv.x).Add(bv.y).Add(bv.z).Add(bot != null ? bot.Health : 0f);

        // 感知器真值與外掛拿到的結果
        EnemyPerceptor.Detection truth = perceptor != null ? perceptor.Truth : default;
        EnemyPerceptor.Detection output = perceptor != null ? perceptor.Output : default;
        w.Add(truth.detected).Add(truth.visibleRatio).Add(truth.angleError.x).Add(truth.angleError.y)
         .Add(truth.screenOffset.x).Add(truth.screenOffset.y);
        w.Add(output.detected).Add(output.angleError.x).Add(output.angleError.y)
         .Add((Time.time - output.captureTime) * 1000f).Add(output.delay * 1000f);

        // 輔助與武器
        w.Add(aimAssist != null && aimAssist.Engaged).Add(aimAssist != null ? aimAssist.FovRadius : 0f);
        w.Add(weapon != null ? weapon.Ammo : 0).Add(weapon != null && weapon.IsReloading);
        w.EndRow();
    }

    // MotionCore 的狀態名稱，去掉結尾的 State : Idle / Moving / Jumping / Falling / Crouching / PlayerSlide ...
    string StateName()
    {
        if (playerController == null || playerController.CurrentState == null) return "";
        string name = playerController.CurrentState.GetType().Name;
        return name.EndsWith("State") ? name.Substring(0, name.Length - 5) : name;
    }

    // ===== 事件 =====

    // 這一幀 Raw Input 收到的每一筆原始回報 (時間是各自到達的時間，不是幀時間)
    // 跟 PlayerLook 用的是同一份，所以加總會等於 frames 的 mouse_dx / mouse_dy
    // frame : 套用這一筆的是 frames_N.csv 的第幾列 (從 0 開始)，用時間比對會差一點，因為回報是在幀開頭才一次取出
    void WriteMouseEvents()
    {
        int frame = round.frames.Rows;
        foreach (RawMouseInput.Event e in RawMouseInput.FrameEvents)
        {
            round.mouse.Add(e.t).Add(e.dx).Add(e.dy).Add(e.left).Add(frame).EndRow();
        }
    }

    void SubscribeWeapon(HitscanWeapon weapon)
    {
        if (subscribedWeapon != null)
        {
            subscribedWeapon.Fired -= OnFired;
            subscribedWeapon.HitLanded -= OnHitLanded;
        }
        subscribedWeapon = weapon;
        if (subscribedWeapon != null)
        {
            subscribedWeapon.Fired += OnFired;
            subscribedWeapon.HitLanded += OnHitLanded;
        }
    }

    void OnFired()
    {
        if (round == null) return;
        round.config.shots++;
        WriteEvent("shot");
    }

    void OnHitLanded(BodyPart part, float damage)
    {
        if (round == null) return;
        round.config.hits++;
        WriteEvent("hit", part.ToString(), damage);
    }

    void WriteEvent(string type, string part = null, float damage = -1f, double time = -1)
    {
        if (round == null) return;

        HitscanWeapon weapon = loadout != null ? loadout.Current : null;
        CsvWriter w = round.events;
        w.Add(time >= 0 ? time : Now).Add(type).Add(weapon != null && weapon.data != null ? weapon.data.weaponName : "").Add(part);
        if (damage >= 0f) w.Add(damage); else w.Empty();
        w.Add(round.bot != null ? round.bot.Health : 0f).Add(weapon != null ? weapon.Ammo : 0);
        w.EndRow();
    }

    static double Now => Time.realtimeSinceStartupAsDouble;
}
