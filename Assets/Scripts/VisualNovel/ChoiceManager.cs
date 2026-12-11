using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class ChoiceManager : MonoBehaviour
{
    [Header("選択肢全体")]
    [SerializeField] private GameObject choicePanel;

    [Header("選択肢1")]
    [SerializeField] private Button choiceButton1;
    [SerializeField] private TMP_Text choiceText1;

    [Header("選択肢2")]
    [SerializeField] private Button choiceButton2;
    [SerializeField] private TMP_Text choiceText2;

    [Header("──────────────────────────────")]
    [Header("BackLog")]
    [SerializeField] private BackLogManager backLogManager;

    [Header("──────────────────────────────")]
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;

    private InputActionMap novelActionMap;   // Novel Action Map
    private int selectedChoice = 1;          // 現在選択中の選択肢（1または2）


    // 選択
    private string choice1ID;
    private string choice2ID;


    public bool IsShowing => choicePanel != null && choicePanel.activeSelf;     // 現在、選択肢を表示しているか
    public event Action<string> OnChoiceSelected;    // 選択肢が選ばれたときにIDを通知する

    #region 初期
    private void Awake()
    {
        // イベント登録
        choiceButton1?.onClick.AddListener(OnClickChoice1);
        choiceButton2?.onClick.AddListener(OnClickChoice2);
        // 選択肢を非表示
        HideChoices();
    }

    /// <summary>
    /// 初期化
    /// </summary>
    private void Start()
    {
        // Novel Action Mapを取得
        novelActionMap = inputActions.FindActionMap("Novel", true);
    }

    private void OnDestroy()
    {
        // イベント解除
        choiceButton1?.onClick.RemoveListener(OnClickChoice1);
        choiceButton2?.onClick.RemoveListener(OnClickChoice2);
    }
    #endregion


    #region Update()

    /// <summary>
    /// 選択肢の入力操作
    /// </summary>
    private void Update()
    {
        // 選択肢が表示されていなければ何もしない
        if (!IsShowing)
            return;

        // バックログ表示中は選択状態を解除して操作を無効化
        if (backLogManager.IsOpen)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            return;
        }

        // 上方向
        if (novelActionMap.FindAction("ChoiceUp").WasPressedThisFrame())
        {
            MoveSelection(-1);
        }

        // 下方向
        if (novelActionMap.FindAction("ChoiceDown").WasPressedThisFrame())
        {
            MoveSelection(1);
        }

        // 決定
        if (novelActionMap.FindAction("ChoiceConfirm").WasPressedThisFrame())
        {
            ConfirmSelection();
        }
    }
    #endregion


    #region 選択肢を表示

    /// <summary>
    /// 選択肢を表示する
    /// </summary>
    public void ShowChoices(
        string text1,
        string id1,
        string text2,
        string id2)
    {
        choice1ID = id1;
        choice2ID = id2;

        bool hasChoice1 = !string.IsNullOrEmpty(text1);
        bool hasChoice2 = !string.IsNullOrEmpty(text2);

        // 選択肢のテキスト
        if (choiceText1 != null)
        {
            choiceText1.text = text1;
        }
        if (choiceText2 != null)
        {
            choiceText2.text = text2;
        }

        // 選択肢のボタンの有効無効切替
        if (choiceButton1 != null)
        {
            choiceButton1.gameObject.SetActive(hasChoice1);
        }
        if (choiceButton2 != null)
        {
            choiceButton2.gameObject.SetActive(hasChoice2);
        }

        // 選択肢のパネルの有効無効切替
        if (choicePanel != null)
        {
            choicePanel.SetActive(hasChoice1 || hasChoice2);
        }

        // 選択可能な最初の選択肢を選択
        selectedChoice = hasChoice1 ? 1 : 2;
        UpdateSelection();
    }
    #endregion

    #region 選択肢の非表示

    /// <summary>
    /// 選択肢を非表示にする
    /// </summary>
    public void HideChoices()
    {
        if (choicePanel != null)
        {
            choicePanel.SetActive(false);
        }

        // 選択状態を解除
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
    #endregion


    #region 選択肢の移動

    /// <summary>
    /// 選択肢を移動する
    /// </summary>
    private void MoveSelection(int direction)
    {
        // 選択可能なボタンを確認
        bool hasChoice1 = choiceButton1 != null && choiceButton1.gameObject.activeSelf;
        bool hasChoice2 = choiceButton2 != null && choiceButton2.gameObject.activeSelf;

        if (!hasChoice1 && !hasChoice2)
            return;

        // 選択肢が1つだけの場合
        if (hasChoice1 && !hasChoice2)
        {
            selectedChoice = 1;
        }
        else if (!hasChoice1 && hasChoice2)
        {
            selectedChoice = 2;
        }
        else
        {
            // 1と2を切り替える
            selectedChoice = selectedChoice == 1 ? 2 : 1;
        }

        UpdateSelection(); // 選択中のボタンを更新
    }

    /// <summary>
    /// 選択中のボタンを更新
    /// </summary>
    private void UpdateSelection()
    {
        Button targetButton = selectedChoice == 1 ? choiceButton1 : choiceButton2;

        if (targetButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(targetButton.gameObject);
        }
    }

    /// <summary>
    /// 選択中の選択肢を決定
    /// </summary>
    private void ConfirmSelection()
    {
        if (selectedChoice == 1 && choiceButton1 != null && choiceButton1.gameObject.activeSelf)
        {
            choiceButton1.onClick.Invoke();
        }
        else if (selectedChoice == 2 && choiceButton2 != null && choiceButton2.gameObject.activeSelf)
        {
            choiceButton2.onClick.Invoke();
        }
    }
    #endregion


    #region 選択肢を選択

    /// <summary>
    /// 選択肢１
    /// </summary>
    private void OnClickChoice1()
    {
        //if (!string.IsNullOrEmpty(choice1ID))
        //{
        //    OnChoiceSelected?.Invoke(choice1ID);
        //}

        // ジャンプ先IDが空でも、選択されたことを通知する
        OnChoiceSelected?.Invoke(choice1ID ?? "");
    }

    /// <summary>
    /// 選択肢２
    /// </summary>
    private void OnClickChoice2()
    {
        //if (!string.IsNullOrEmpty(choice2ID))
        //{
        //    OnChoiceSelected?.Invoke(choice2ID);
        //}

        // ジャンプ先IDが空でも、選択されたことを通知する
        OnChoiceSelected?.Invoke(choice2ID ?? "");
    }
    #endregion
}