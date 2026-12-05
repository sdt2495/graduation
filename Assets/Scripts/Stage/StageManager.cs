
using UnityEngine;

public class StageManager : MonoBehaviour
{
    public static StageManager Instance { get; private set; }

    [Header("ステージ設定")]
    [SerializeField] private StageData[] stages;

    // 現在のステージ番号（0から開始）
    private int currentStageIndex = 0;

    // 現在のステージ内の敵番号（0から開始）
    private int currentEnemyIndex = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // 現在のステージ情報を取得
    public StageData GetCurrentStageData()
    {
        if (stages == null ||
            currentStageIndex < 0 ||
            currentStageIndex >= stages.Length)
        {
            Debug.LogError("現在のステージ情報がありません。");
            return null;
        }

        return stages[currentStageIndex];
    }

    // 現在の敵データを取得
    public EnemyData GetCurrentEnemyData()
    {
        StageData stage = GetCurrentStageData();

        if (stage == null ||
            stage.enemyDatas == null ||
            currentEnemyIndex < 0 ||
            currentEnemyIndex >= stage.enemyDatas.Count)
        {
            Debug.LogError("現在の敵データがありません。");
            return null;
        }

        return stage.enemyDatas[currentEnemyIndex];
    }

    // 現在のステージの敵の総数を取得
    public int GetCurrentEnemyCount()
    {
        StageData stage = GetCurrentStageData();

        if (stage == null || stage.enemyDatas == null)
            return 0;

        return stage.enemyDatas.Count;
    }

    // 現在何体目の敵か取得（1始まり）
    public int GetCurrentEnemyNumber()
    {
        return currentEnemyIndex + 1;
    }

    // 現在の敵を含めた残り敵数を取得
    public int GetRemainingEnemyCount()
    {
        return GetCurrentEnemyCount() - currentEnemyIndex;
    }

    // 次の敵が存在するか
    public bool HasNextEnemy()
    {
        return currentEnemyIndex + 1 < GetCurrentEnemyCount();
    }

    // 次の敵へ進む
    public bool NextEnemy()
    {
        if (!HasNextEnemy())
        {
            Debug.Log("このステージに次の敵はいません。");
            return false;
        }

        currentEnemyIndex++;
        return true;
    }

    // 現在の会話CSV名を取得
    public string GetCurrentDialogue()
    {
        StageData stage = GetCurrentStageData();

        if (stage == null)
            return null;

        return stage.dialogueCsvName;
    }

    // 次のステージが存在するか
    public bool HasNextStage()
    {
        return stages != null &&
               currentStageIndex + 1 < stages.Length;
    }

    // 次のステージへ進む
    public bool NextStage()
    {
        if (!HasNextStage())
        {
            Debug.Log("最終ステージです。");
            return false;
        }

        currentStageIndex++;

        // 新しいステージでは敵番号を最初に戻す
        currentEnemyIndex = 0;

        return true;
    }

    // 現在のステージ番号を取得（1始まり）
    public int GetCurrentStageNumber()
    {
        return currentStageIndex + 1;
    }

    // ステージ数を取得
    public int GetStageCount()
    {
        return stages == null ? 0 : stages.Length;
    }

    // 強化シーンから戻ってきたか
    public bool IsReturningFromUpgrade { get; private set; }

    public void SetReturningFromUpgrade()
    {
        IsReturningFromUpgrade = true;
    }

    public bool ConsumeReturningFromUpgrade()
    {
        if (!IsReturningFromUpgrade)
            return false;

        IsReturningFromUpgrade = false;
        return true;
    }
}
