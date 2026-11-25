using UnityEngine;
using UnityEngine.InputSystem;

// 第一人稱視角 : 掛在 Player 底下的 CameraRoot 上，Main Camera 放在 CameraRoot 底下
// 靈敏度與 FOV 讀取 StartUI 存的 GameSettings
public class PlayerLook : MonoBehaviour
{
    [Header("參照")]
    [Tooltip("Main Camera")]
    public Camera targetCamera;

    [Tooltip("Player 身上的 CapsuleCollider，用來讓視角高度跟著站/蹲改變")]
    public CapsuleCollider bodyCapsule;

    [Header("視角高度")]
    [Tooltip("眼睛距離膠囊頂端的距離 (m)")]
    public float eyeOffsetFromTop = 0.1f;

    [Tooltip("站/蹲切換時視角高度的跟隨速度，越大越快")]
    public float eyeHeightSpeed = 12f;

    [Header("視角限制")]
    public float maxPitch = 89f;

    // 與 Apex / Source 引擎相同 : 每 1 單位滑鼠位移轉 0.022° × 靈敏度
    private const float DegreesPerCount = 0.022f;

    // Apex 的 FOV 是以 4:3 畫面為基準的水平 FOV
    private const float FovBaseAspect = 4f / 3f;

    private float sensitivity = 1f;
    private float fovSetting = 90f;
    private float yaw;
    private float pitch;
    private float lastAspect;

    // ===== 給輔助腳本用的接口 =====

    // 平滑跟槍 : 這一幀要額外加上的滑鼠位移 (與滑鼠同單位)，用完會歸零
    private Vector2 pendingAssistDelta;

    public void AddAssistDelta(Vector2 delta)
    {
        pendingAssistDelta += delta;
    }

    // 新回合開始時清掉上一回合還沒套用的輔助量
    public void ClearAssistDelta()
    {
        pendingAssistDelta = Vector2.zero;
    }

    // ===== 後座力 =====
    // 後座力是疊在滑鼠視角上的一層獨立偏移 (度)，不會改到 yaw / pitch，停火後自己回正
    // x = 往右，y = 往上 ; 記錄器之後可以把它和滑鼠輸入分開存
    public Vector2 RecoilOffset { get; private set; }

    private float recoilRecoverDelay;
    private float recoilRecoverSpeed;
    private float timeSinceRecoil;

    // recoverDelay : 最後一發後多久開始回正 (秒) ; recoverSpeed : 回正速度 (度/秒)
    public void AddRecoil(Vector2 kick, float recoverDelay, float recoverSpeed)
    {
        RecoilOffset += kick;
        recoilRecoverDelay = recoverDelay;
        recoilRecoverSpeed = recoverSpeed;
        timeSinceRecoil = 0f;
    }

    // ===== 給記錄器用 =====
    public float Yaw => yaw;                         // 滑鼠 + 輔助累積的水平角度 (度)，不含後座力
    public float Pitch => -pitch;                    // 同上的垂直角度，往上為正
    public Vector2 LastMouseDelta { get; private set; }  // 這一幀玩家的滑鼠位移 (滑鼠單位)
    public Vector2 LastAssistDelta { get; private set; } // 這一幀平滑跟槍加的量 (滑鼠單位)

    // =============================

    void Start()
    {
        GameSettings settings = GameSettings.Load();
        sensitivity = (float)settings.sensitivity;
        fovSetting = settings.fov;

        yaw = transform.eulerAngles.y;
        pitch = 0f;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        ApplyFov();
    }

    void Update()
    {
        // 玩家輸入來自 Raw Input (跟記錄器寫進 mouse_N.csv 的是同一份) ; 暫停時不讀，視角不會跟著轉
        Vector2 mouseDelta = PauseMenu.IsPaused ? Vector2.zero : RawMouseInput.FrameDelta;

        LastMouseDelta = mouseDelta;
        LastAssistDelta = pendingAssistDelta;

        // 玩家輸入 + 輔助位移
        Vector2 totalDelta = mouseDelta + pendingAssistDelta;
        pendingAssistDelta = Vector2.zero;

        float degreesPerCount = DegreesPerCount * sensitivity;
        yaw += totalDelta.x * degreesPerCount;
        pitch -= totalDelta.y * degreesPerCount; // 滑鼠往上 = 抬頭
        pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);

        UpdateRecoilRecovery();

        // 最終視角 = 滑鼠 (含輔助) 的角度 + 後座力偏移
        float viewPitch = Mathf.Clamp(pitch - RecoilOffset.y, -maxPitch, maxPitch);
        transform.rotation = Quaternion.Euler(viewPitch, yaw + RecoilOffset.x, 0f);

        UpdateEyeHeight();

        // 視窗比例改變時重新計算 FOV
        if (targetCamera != null && !Mathf.Approximately(targetCamera.aspect, lastAspect))
        {
            ApplyFov();
        }
    }

    void UpdateRecoilRecovery()
    {
        if (RecoilOffset == Vector2.zero) return;

        timeSinceRecoil += Time.deltaTime;
        if (timeSinceRecoil < recoilRecoverDelay) return;

        RecoilOffset = Vector2.MoveTowards(RecoilOffset, Vector2.zero, recoilRecoverSpeed * Time.deltaTime);
    }

    void UpdateEyeHeight()
    {
        if (bodyCapsule == null) return;

        float targetY = bodyCapsule.center.y + bodyCapsule.height * 0.5f - eyeOffsetFromTop;
        Vector3 pos = transform.localPosition;
        pos.y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-eyeHeightSpeed * Time.deltaTime));
        transform.localPosition = pos;
    }

    // 取目前畫面能容下的最大 4:3 區域，FOV 設定值就是這塊區域的水平 FOV
    // 例 : 1920×1080 → 中間的 1440×1080 ; 比 4:3 窄的畫面 → 整個寬度
    void ApplyFov()
    {
        if (targetCamera == null) return;

        lastAspect = targetCamera.aspect;
        float aspect = Mathf.Min(lastAspect, FovBaseAspect);
        targetCamera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(fovSetting, aspect);
    }
}
