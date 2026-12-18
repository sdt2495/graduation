using UnityEngine;
using UnityEngine.SceneManagement;
public enum GamePhase
{
    Dialogue,
    BattlePreparation,
    Battle,
    Upgrade,
    StageClear,
    GameOver
}

public class GameManager : MonoBehaviour
{
    [SerializeField] private BattleEnemySpawner enemySpawner;

    [Header("マネージャー設定")]
    [SerializeField] private StageManager stageManager;

    [Header("会話管理")]
    [SerializeField] private GameFlowManager gameFlowManager;

    [Header("背景")]
    [SerializeField] private SpriteRenderer backgroundRenderer;

    [SerializeField] private BattaleCommandManager commandManager;
    [SerializeField] private BattleManager battleManager;

    [Header("UI表示管理")]
    [SerializeField] private GameObject commandUIRoot;
    [SerializeField] private GameObject hpUIRoot;
    [SerializeField] private GameObject comboUIRoot;

    [SerializeField] private WorldHPBarFollower worldHPBarFollower;
    [SerializeField] private GameObject characterHPUI;

    private GamePhase currentPhase;

    public void Start()
    {
        // PlayerStatsの存在確認と初期化
        PlayerStats playerStats = PlayerStats.Instance;

        if (playerStats == null)
        {
            GameObject manager = new GameObject("PlayerStatsManager");
            playerStats = manager.AddComponent<PlayerStats>();
        }

        playerStats.InitializeIfNeeded(50f);

        // StageManagerの参照を取得
        if (stageManager == null)
        {
            stageManager = StageManager.Instance;
        }

        if (stageManager == null)
        {
            Debug.LogError("StageManagerが見つかりません。");
            return;
        }

        // GameFlowManagerの参照を取得
        if (gameFlowManager == null)
        {
            gameFlowManager = GameFlowManager.Instance;
        }

        if (gameFlowManager == null)
        {
            Debug.LogError("GameFlowManagerが見つかりません。");
            return;
        }

        // 強化シーンから戻ってきた場合
        if (stageManager.ConsumeReturningFromUpgrade())
        {
            // 次のステージがあるか確認
            if (stageManager.HasNextStage())
            {
                stageManager.NextStage();
                SetCurrentStageBackground();
                ChangePhase(GamePhase.Dialogue);
            }
            else
            {
                ChangePhase(GamePhase.StageClear);
            }
        }
        else
        {
            // 通常起動
            SetCurrentStageBackground();
            ChangePhase(GamePhase.Dialogue);
        }
    }

    private void Update()
    {
        // デバッグ用：F1キーで準備画面へ移行
        if (Input.GetKeyDown(KeyCode.F1))
        {
            ChangePhase(GamePhase.BattlePreparation);
        }
    }

    private void ChangePhase(GamePhase nextphase)
    {
        currentPhase = nextphase;

        // 戦闘準備・戦闘中だけUIを表示
        bool showBattleUI =
            currentPhase == GamePhase.BattlePreparation ||
            currentPhase == GamePhase.Battle;

        // 会話・強化・ステージクリア・ゲームオーバー中はHPUIを非表示
        if (currentPhase == GamePhase.Dialogue ||
            currentPhase == GamePhase.Upgrade ||
            currentPhase == GamePhase.StageClear ||
            currentPhase == GamePhase.GameOver)
        {
            SetHPUIVisible(false, false);
        }

        switch (currentPhase)
        {
            case GamePhase.Dialogue:
                StartDialogue();
                break;

            case GamePhase.BattlePreparation:
                StartBattlePreparation();
                break;

            case GamePhase.Battle:
                StartBattle();
                break;

            case GamePhase.Upgrade:
                StartUpgrade();
                break;

            case GamePhase.StageClear:
                StartStageClear();
                break;

            case GamePhase.GameOver:
                StartGameOver();
                break;
        }
    }

    private void StartDialogue()
    {
        Debug.Log("会話パート開始");

        // 現在のステージに設定されているCSV名を取得
        string dialogueName = stageManager.GetCurrentDialogue();

        if (string.IsNullOrEmpty(dialogueName))
        {
            Debug.LogError("会話CSV名が設定されていません。");
            return;
        }

        // GameFlowManagerが存在するか確認
        if (gameFlowManager == null)
        {
            Debug.LogError("GameFlowManagerが設定されていません。");
            return;
        }

        // 会話を再生
        gameFlowManager.PlayConversation(dialogueName, () =>
        {
            Debug.Log("会話が終了しました！");

            // 会話終了後に戦闘準備へ移行
            ChangePhase(GamePhase.BattlePreparation);
        });
    }

    private void StartBattlePreparation()
    {
        Debug.Log("戦闘準備開始");

        // 現在のステージの敵データを取得
        EnemyData enemyData = stageManager.GetCurrentEnemyData();

        if (enemyData == null)
            return;

        // 現在の敵を生成
        enemySpawner.SpawnCurrentEnemy();

        // コマンド選択画面を表示
        commandManager.ShowBattleCommandSelection();
    }

    private void StartBattle()
    {
        Debug.Log("戦闘開始");
        battleManager.StartBattle();
    }

    private void StartUpgrade()
    {
        Debug.Log("強化パート開始");

        stageManager.SetReturningFromUpgrade();

        UnityEngine.SceneManagement.SceneManager.LoadScene("StatusRadar");
    }

    private void StartStageClear()
    {
        Debug.Log("ステージクリア");
    }

    private void StartGameOver()
    {
        Debug.Log("ゲームオーバー");
    }

    public void SetBackground(EnemyData data)
    {
        if (data == null || backgroundRenderer == null)
        {
            Debug.LogWarning("背景の設定に失敗しました。");
            return;
        }

        if (data.backgroundSprite == null)
        {
            Debug.LogWarning("EnemyDataに背景画像が設定されていません。");
            return;
        }

        backgroundRenderer.sprite = data.backgroundSprite;
    }

    private void SetCurrentStageBackground()
    {
        EnemyData enemyData = stageManager.GetCurrentEnemyData();

        if (enemyData == null)
        {
            Debug.LogError("現在のステージのEnemyDataがありません。");
            return;
        }

        enemySpawner.SetBackground(enemyData);
    }

    public bool StartBattlePhase()
    {
        Debug.Log($"現在のフェーズ：{currentPhase}");

        if (currentPhase != GamePhase.BattlePreparation)
        {
            Debug.LogWarning("BattlePreparationではないため戦闘開始できません。");
            return false;
        }

        ChangePhase(GamePhase.Battle);

        return true;
    }

    public void ChangeToUpgradePhase()
    {
        if (currentPhase != GamePhase.Battle)
            return;

        // 次のステージが存在しない場合
        if (!stageManager.HasNextStage())
        {
            ChangePhase(GamePhase.StageClear);
            return;
        }

        // 次のステージが存在する場合は強化シーンへ
        ChangePhase(GamePhase.Upgrade);
    }

    // ステージ内に次の敵がいるか
    public bool HasNextEnemy()
    {
        return stageManager.HasNextEnemy();
    }

    // 敵撃破後の進行処理
    public void ProceedAfterEnemyDefeated()
    {
        // 次の敵がいる場合
        if (HasNextEnemy())
        {
            if (!NextEnemy())
                return;

            // 次の敵の戦闘準備へ
            ChangePhase(GamePhase.BattlePreparation);
            return;
        }

        // 次の敵がいない場合は強化フェーズへ
        ChangeToUpgradePhase();
    }

    // 次の敵へ進む
    public bool NextEnemy()
    {
        return stageManager.NextEnemy();
    }

    /// <summary>
    /// 各UIの表示・非表示
    /// </summary>
    /// <param name="isVisible"></param>
    private void SetBattleUIVisible(bool isVisible)
    {
        if (commandUIRoot != null)
            commandUIRoot.SetActive(isVisible);

        // hpUIRootの切り替えはここから外す

        if (comboUIRoot != null)
            comboUIRoot.SetActive(isVisible);
    }

    public void ReturnToBattlePreparation()
    {
        if (currentPhase != GamePhase.Battle) return;

        currentPhase = GamePhase.BattlePreparation;
    }

    public void SetHPUIVisible(bool worldVisible, bool characterVisible)
    {
        if (worldHPBarFollower != null)
            worldHPBarFollower.SetVisible(worldVisible);

        if (characterHPUI != null)
            characterHPUI.SetActive(characterVisible);
    }
}