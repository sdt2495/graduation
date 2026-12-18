using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System.Runtime.CompilerServices;

public enum CommandType
{
    Up,
    Down,
    Left,
    Right
}

public enum CheckResult
{
    Success,   // 途中成功
    Complete,  // 全部成功
    Miss       // 失敗
}


public class Enemy : MonoBehaviour
{
    private List<CommandType> currentCommaneds = new List<CommandType>();
    private int currentIndex = 0;
    // 現在の入力列ですでにMISSしたか
    private bool hasMissed = false;

    // ミスしたコマンドのindex
    private int missIndex = -1;

    [Header("ステータスデータ")]
    [SerializeField] private EnemyData enemyData;

    private EnemyStatus status;

    [Header("ダメージ表示")]

    public GameObject damageTextPrefab;

    public Transform damagePoint;

    public Canvas targetCanvas;

    [Header("クリティカル設定")]
    [Range(0, 100)]
    public float criticalChance = 20f;
    public float criticalMultiplier = 1.2f;

    [Header("ダメージフラッシュ")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color flashColor = Color.red;

    [Header("攻撃エフェクト")]
    [SerializeField] private GameObject attackEffect;
    private Animator attackEffectAnimator;
    [SerializeField] private float attackEffectDuration = 0.7f;

    // ドロップゴールド
    private int dropGold;

    public int DropGold => dropGold;

    private Coroutine coroutine;

    /// <summary>
    /// EnemyDataから各ステータスと画像を設定
    /// </summary>
    /// <param name="data"></param>
    public void Initialize(EnemyData data)
    {
        status = new EnemyStatus(data);

        // ドロップゴールドを設定
        dropGold = data.dropGold;

        // 敵の画像を設定
        if (data.enemySprite != null && spriteRenderer != null)
        {
            spriteRenderer.sprite = data.enemySprite;
        }
    }
    // 外部参照用
    public int CurrentHP => status.CurrentHP;
    public int MaxHP => status.MaxHP;
    public int Attack => status.Attack;
    public int Defense => status.Defense;

    private void Awake()
    {
        if (attackEffect != null)
        {
            attackEffectAnimator = attackEffect.GetComponent<Animator>();

            attackEffect.SetActive(false);
        }
    }

    /// <summary>
    /// 敵がダメージを受ける処理
    /// </summary>
    /// <param name="damage"></param>
    public void Damage(int damage)
    {
        // クリティカル判定（敵側で実行）
        bool isCritical = Random.Range(0f, 100f) < criticalChance;

        if (isCritical)
        {
            damage = Mathf.RoundToInt(damage * criticalMultiplier);
        }
        
        status.TakeDamage(damage);

        // 白くフラッシュ
        if(coroutine != null)
        {
            StopCoroutine(coroutine);
        }

        coroutine = StartCoroutine(FlashWhite());

        // ダメージ表示
        if (damageTextPrefab != null && damagePoint != null && targetCanvas != null)
        {
            GameObject obj = Instantiate(
                damageTextPrefab,
                targetCanvas.transform,
                false
            );

            RectTransform rect = obj.GetComponent<RectTransform>();

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(
                null,
                damagePoint.position
            );

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                targetCanvas.GetComponent<RectTransform>(),
                screenPos,
                null,
                out Vector2 localPos
            );

            rect.anchoredPosition = localPos;

            DamageTextkari damageText = obj.GetComponent<DamageTextkari>();

            if (damageText != null)
            {
                damageText.ShowDamage(damage, isCritical);
            }
        }
    }

    /// <summary>
    /// 敵が死亡しているか
    /// </summary>
    /// <returns></returns>
    public bool IsDead()
    {
        return status.IsDead();
    }

    /// <summary>
    /// 敵の死亡処理
    /// </summary>
    public void Die()
    {
        // 敵の死亡処理
    }

    private IEnumerator FlashWhite()
    {
        spriteRenderer.color = flashColor;

        yield return new WaitForSeconds(flashDuration);

        spriteRenderer.color = normalColor;

        coroutine = null;
    }

    public void ResetCommand()
    {
        currentIndex = 0;
        missIndex = -1;
        hasMissed = false;
    }

    /// <summary>
    /// 正しい入力がされたらクリア
    /// </summary>
    /// <param name="inputcommaned"></param>
    /// <returns></returns>
    public CheckResult Check(CommandType inputcommaned)
    {
        // 入力列が空、または入力が終了している場合
        if (currentIndex < 0 || currentIndex >= currentCommaneds.Count)
        {
            Debug.LogWarning("入力可能なコマンドがありません。");
            return CheckResult.Miss;
        }

        if (inputcommaned == currentCommaneds[currentIndex])
        {
            currentIndex++;

            if (currentIndex >= currentCommaneds.Count)
            {
                return CheckResult.Complete;
            }

            return CheckResult.Success;
        }

        missIndex = currentIndex;
        hasMissed = true;
        currentIndex++;

        return CheckResult.Miss;
    }

    /// <summary>
    /// ダメージポップアップ用キャンバス
    /// </summary>
    public void SetDamageCanvas(Canvas canvas)
    {
        targetCanvas = canvas;
    }

    public void SetRandomCommands()
    {
        if (PlayerStats.Instance == null ||!PlayerStats.Instance.IsInitialized)
        {
            Debug.LogError("PlayerStatsが存在しない、または初期化されていません");
            return;
        }

        currentCommaneds.Clear();
        currentIndex = 0;
        missIndex = -1;

        int count = CommandGenerator.GetCommandCount(PlayerStats.Instance.TEC);

        for (int i = 0; i < count; i++)
        {
            currentCommaneds.Add((CommandType)Random.Range(0, 4));
        }
    }

    public void SetCommands(List<CommandType> commands)
    {
        currentCommaneds.Clear();

        // NEXTのコマンドを現在のコマンドとして設定
        currentCommaneds.AddRange(commands);

        currentIndex = 0;
        missIndex = -1;
        hasMissed = false;
    }

    public List<CommandType> GetCommands() { return currentCommaneds; }

    public int GetCurrentIndex()
    {
        return currentIndex;
    }

    public int GetMissIndex()
    {
        return missIndex;
    }

    public bool IsCommandFinished()
    {
        return currentIndex >= currentCommaneds.Count;
    }

    /// <summary>
    /// プレイヤーに与えるダメージを計算する
    /// </summary>
    public int CalculateDamageToPlayer()
    {
        if (PlayerStats.Instance == null ||
            !PlayerStats.Instance.IsInitialized)
        {
            Debug.LogError("PlayerStatsが存在しない、または初期化されていません。");
            return 0;
        }

        int playerDefense = Mathf.RoundToInt(PlayerStats.Instance.DEF);

        return status.CalculateDamage(playerDefense);
    }

    /// <summary>
    /// 現在の入力列で適用するダメージ倍率
    /// MISS後の成功は入力列倍率を適用しない
    /// </summary>
    public float GetCurrentDamageMultiplier()
    {
        if (hasMissed)
        {
            return 1f;
        }

        return ArrowDamageCalculator.GetLengthMultiplier(
            currentCommaneds.Count
        );
    }

    private Coroutine attackEffectCoroutine;

    /// <summary>
    /// 攻撃エフェクトを再生する
    /// </summary>
    public void PlayAttackEffect()
    {
        if (attackEffect == null || attackEffectAnimator == null)
        {
            Debug.LogWarning("攻撃エフェクトが設定されていません。");
            return;
        }

        if (attackEffectCoroutine != null)
        {
            StopCoroutine(attackEffectCoroutine);
        }

        attackEffect.SetActive(true);
        attackEffectAnimator.Play(0, 0, 0f);

        attackEffectCoroutine = StartCoroutine(HideAttackEffect());
    }

    /// <summary>
    /// 被弾エフェクトが再生中か
    /// </summary>
    public bool IsAttackEffectPlaying()
    {
        return attackEffectCoroutine != null;
    }

    /// <summary>
    /// 攻撃エフェクトの再生終了後に非表示にする
    /// </summary>
    private IEnumerator HideAttackEffect()
    {
        yield return new WaitForSeconds(attackEffectDuration);

        attackEffect.SetActive(false);
        attackEffectCoroutine = null;
    }
}
