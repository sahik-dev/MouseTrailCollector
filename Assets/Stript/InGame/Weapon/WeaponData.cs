using UnityEngine;

// 一把槍的數值，一把槍一份資產
// 建立方式 : Project 視窗右鍵 → Create → Mouse Trail Collector → Weapon Data
[CreateAssetMenu(menuName = "Mouse Trail Collector/Weapon Data", fileName = "WeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("基本")]
    [Tooltip("要和 StartUI 存的武器名稱一致 : M1911 / AK74 / Uzi / Benelli_M4")]
    public string weaponName = "M1911";

    [Tooltip("勾選 = 全自動 (按住連發)，不勾 = 半自動 (點一下一發)")]
    public bool fullAuto = false;

    [Header("傷害")]
    [Tooltip("每顆彈丸打身體的傷害，頭 ×1.5、腿 ×0.7")]
    public float damage = 50f;

    [Tooltip("每發的彈丸數，霰彈槍才會大於 1")]
    public int pellets = 1;

    [Tooltip("霰彈的散布半徑 (度)，彈丸排成固定圖案 : 中間 1 顆，其餘平均排在這個半徑的圓上")]
    public float pelletSpread = 0f;

    [Tooltip("射程 (m)")]
    public float range = 200f;

    [Header("射速與彈匣")]
    [Tooltip("兩發之間的最短間隔 (秒)")]
    public float fireInterval = 0.143f;

    public int magazineSize = 12;

    [Tooltip("戰術換彈時間 (秒) : 彈匣裡還有子彈時")]
    public float reloadTime = 1.2f;

    [Tooltip("空彈匣換彈時間 (秒) : 打光才換，通常比較久 (Apex 也是這樣) ; 填 0 = 跟戰術換彈一樣")]
    public float emptyReloadTime = 0f;

    [Header("後座力 : 垂直 (度/發，往上)")]
    [Tooltip("連射的前幾發")]
    public int verticalFirstShots = 5;
    public float verticalFirst = 0f;

    [Tooltip("之後的每一發")]
    public float verticalAfter = 0f;

    [Header("後座力 : 水平 S 形 (度/發)")]
    [Tooltip("每發往左或往右的固定量")]
    public float horizontalStep = 0f;

    [Tooltip("第幾發開始往右 (含)")]
    public int horizontalRightFrom = 6;

    [Tooltip("第幾發開始改往左 (含)")]
    public int horizontalLeftFrom = 16;

    [Tooltip("第幾發之後就不再左右飄")]
    public int horizontalEndAt = 25;

    [Tooltip("每發額外加上的隨機左右量 (± 度)")]
    public float horizontalRandom = 0f;

    [Header("後座力 : 回正")]
    [Tooltip("最後一發後多久開始回正 (秒)")]
    public float recoverDelay = 0.15f;

    [Tooltip("回正速度 (度/秒)")]
    public float recoverSpeed = 10f;

    [Header("畫面效果 (不影響準心)")]
    [Tooltip("開槍時槍模型往後退的距離 (m)")]
    public float modelKickBack = 0.03f;
}
