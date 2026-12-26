using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 設定画面のコントローラー・キーボード・マウス操作を管理
/// </summary>
public class ConfigInputManager : MonoBehaviour
{
    [Header("Input System")]
    [SerializeField] private InputActionAsset inputActions;    // Config Action Mapが含まれているInput Actions

    [Header("ConfigManager")]
    [SerializeField] private ConfigManager configManager;    // 設定画面を閉じる処理を呼び出す

    [Header("選択項目")]
    [SerializeField] private Selectable[] selectableItems; // 上から順番に選択可能な項目を登録する

    [Header("スクロール設定")]
    [SerializeField] private ScrollRect scrollRect;     // 設定項目が配置されているScroll View
    [SerializeField, Min(0f)] private float scrollPadding = 30f;        // 選択項目や次の項目とViewportの端との間に設ける余白

    [Header("スライダー操作設定")]
    [SerializeField, Range(0.01f, 1f)] private float sliderStepRate = 0.05f;// 左右入力1回あたりの変化量（スライダーの範囲に対する割合）

    private InputActionMap configActionMap;    // 設定画面専用のAction Map




    // 設定画面を開く前のナビゲーション設定を保存する
    private EventSystem eventSystem;
    private bool previousSendNavigationEvents;



    #region 初期化・イベント登録

    private void OnEnable()
    {
        // Input Actionsの設定を確認
        if(inputActions == null)
        {
            Debug.LogError("Input Actionsが設定されていません");
            return;
        }

        // Config Action Mapを取得
        configActionMap = inputActions.FindActionMap("Config", true);

        // 入力時に実行するイベントを登録
        configActionMap.FindAction("Submit", true).performed += OnSubmit;
        configActionMap.FindAction("Cancel", true).performed += OnCancel;
        configActionMap.FindAction("Up", true).performed += OnUp;
        configActionMap.FindAction("Down", true).performed += OnDown;
        configActionMap.FindAction("Left", true).performed += OnLeft;
        configActionMap.FindAction("Right", true).performed += OnRight;

        // 設定画面の入力を有効化
        configActionMap.Enable();
    }

    private void Start()
    {
        // 現在有効なEventSystemを取得する
        eventSystem = EventSystem.current;

        if(eventSystem != null)
        {
            // 元のナビゲーション設定を保存する
            previousSendNavigationEvents = eventSystem.sendNavigationEvents;

            // Unity標準のナビゲーションを無効化する
            // 設定画面の入力はConfigInputManagerで処理する
            eventSystem.sendNavigationEvents = false;
        }


        // 設定画面を開いたときに最初の項目を選択する
        SelectFirstItem();
    }

    private void OnDisable()
    {
        // 設定画面を閉じる際に、元のナビゲーション設定を復元する
        if(eventSystem != null)
        {
            eventSystem.sendNavigationEvents = previousSendNavigationEvents;
            eventSystem = null;
        }

        // Action Mapが取得されていない場合は処理
        if(configActionMap == null)
        {
            return;
        }

        // 設定画面の入力を無効化
        configActionMap.Disable();

        // 登録したイベントを解除
        configActionMap.FindAction("Submit").performed -= OnSubmit;
        configActionMap.FindAction("Cancel").performed -= OnCancel;
        configActionMap.FindAction("Up").performed -= OnUp;
        configActionMap.FindAction("Down").performed -= OnDown;
        configActionMap.FindAction("Left").performed -= OnLeft;
        configActionMap.FindAction("Right").performed -= OnRight;
    }
    #endregion


    #region マウスホイール操作

    private void Update()
    {
        // 入力が無効、またはマウスが存在しない場合は処理しない
        if(configActionMap == null || !configActionMap.enabled)
        {
            return;
        }
        if(Mouse.current == null)
        {
            return;
        }

        // マウスホイールの上下入力を取得
        float scroll = Mouse.current.scroll.ReadValue().y;

        // ホイール上で前の項目を選択
        if(scroll > 0)
        {
            MoveSelection(-1);
        }
        // ホイール下で次の項目を選択
        else if(scroll < 0)
        {
            MoveSelection(1);
        }
    }
    #endregion


    #region 決定・キャンセル

    /// <summary>
    /// 選択中のボタンやトグルを決定
    /// </summary>
    private void OnSubmit(InputAction.CallbackContext context)
    {
        if(EventSystem.current == null)
        {
            return;
        }

        // 現在選択されているUIを取得
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if(selected == null)
        {
            SelectFirstItem();
            return;
        }

        // 選択中のUIにSubmit(決定)イベントを送信
        ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    /// <summary>
    /// 設定画面を閉じる
    /// </summary>
    private void OnCancel(InputAction.CallbackContext context)
    {
        // 既存のConfigManagerの処理を呼び出す
        if(configManager != null)
        {
            configManager.OnClickCloseConfigButton();
        }
    }
    #endregion


    #region 上下の項目移動

    /// <summary>
    /// 上の項目へ移動する
    /// </summary>
    private void OnUp(InputAction.CallbackContext context)
    {
        MoveSelection(-1);
    }

    /// <summary>
    /// 下の項目へ移動する
    /// </summary>
    private void OnDown(InputAction.CallbackContext context)
    {
        MoveSelection(1);
    }

    /// <summary>
    /// 最初の選択可能な項目を選択する
    /// </summary>
    private void SelectFirstItem()
    {
        if(EventSystem.current == null || selectableItems == null)
        {
            return;
        }

        foreach(Selectable item in selectableItems)
        {
            // 非表示または操作不能な項目は飛ばす
            if(item == null || !item.IsActive() || !item.IsInteractable())
            {
                continue;
            }

            SelectItem(item);
            return;
        }
    }

    /// <summary>
    /// 指定方向へ選択項目を移動する
    /// direction：-1で上、1で下
    /// </summary>
    private void MoveSelection(int direction)
    {
        if(EventSystem.current == null ||
            selectableItems == null ||
            selectableItems.Length == 0)
        {
            return;
        }

        // 現在選択されているUIを取得する
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        int currentIndex = -1;

        // 登録した項目の中から現在の選択位置を調べる
        for(int i = 0; i < selectableItems.Length; i++)
        {
            if(selectableItems[i] != null &&
                selectableItems[i].gameObject == selected)
            {
                currentIndex = i;
                break;
            }
        }

        // 何も選択されていない場合は最初の項目を選択する
        if(currentIndex == -1)
        {
            SelectFirstItem();
            return;
        }

        // 次の項目から順番に操作可能か確認する
        for(int i = 1; i <= selectableItems.Length; i++)
        {
            // 先頭・末尾で選択位置をループさせる
            int nextIndex = (currentIndex + direction * i + selectableItems.Length) % selectableItems.Length;

            Selectable nextItem = selectableItems[nextIndex];

            // 非表示または操作不能な項目は飛ばす
            if(nextItem == null ||
                !nextItem.IsActive() ||
                !nextItem.IsInteractable())
            {
                continue;
            }

            SelectItem(nextItem, direction);
            return;
        }
    }

    /// <summary>
    /// 指定したUIを選択する
    /// </summary>
    private void SelectItem(Selectable item, int direction = 0)
    {
        // EventSystemの選択対象を変更する
        EventSystem.current.SetSelectedGameObject(item.gameObject);

        // 移動方向を考慮してスクロールする
        ScrollToSelectedItem(item, direction);
    }
    #endregion


    #region スライダーの左右操作

    /// <summary>
    /// 左入力でスライダーの値を減らす
    /// </summary>
    private void OnLeft(InputAction.CallbackContext context)
    {
        ChangeSliderValue(-1);
    }

    /// <summary>
    /// 右入力でスライダーの値を増やす
    /// </summary>
    private void OnRight(InputAction.CallbackContext context)
    {
        ChangeSliderValue(1);
    }

    /// <summary>
    /// 選択中の項目がSliderの場合のみ値を変更する
    /// </summary>
    private void ChangeSliderValue(int direction)
    {
        if(EventSystem.current == null)
        {
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if(selected == null)
        {
            return;
        }

        // 選択中のUIからSliderを取得する
        Slider slider = selected.GetComponent<Slider>();

        // Slider以外の項目では何もしない
        if(slider == null || !slider.IsActive() || !slider.IsInteractable())
        {
            return;
        }

        // スライダーの範囲から1回あたりの変化量を計算する
        float step = (slider.maxValue - slider.minValue) * sliderStepRate;

        // 整数のみのスライダーでは最低でも1ずつ変化させる
        if(slider.wholeNumbers)
        {
            step = Mathf.Max(1f, Mathf.Round(step));
        }

        // 値を変更する
        // valueを変更すると既存のonValueChangedも呼び出される
        slider.value = Mathf.Clamp(slider.value + step * direction, slider.minValue, slider.maxValue);
    }
    #endregion


    #region 自動スクロール

    /// <summary>
    /// 選択項目と、その移動方向にある次の項目が
    /// 見える位置まで自動スクロールする
    /// </summary>
    private void ScrollToSelectedItem(Selectable item, int direction)
    {
        if(scrollRect == null ||
            scrollRect.content == null ||
            scrollRect.viewport == null)
        {
            return;
        }

        RectTransform viewport = scrollRect.viewport;
        RectTransform content = scrollRect.content;
        RectTransform itemRect = item.GetComponent<RectTransform>();

        // Content外の項目はスクロールの対象にしない
        if(itemRect == null || !itemRect.IsChildOf(content))
        {
            return;
        }

        // 選択項目とContentの座標を取得する
        Vector3[] corners = new Vector3[4];

        itemRect.GetWorldCorners(corners);

        // Viewportを基準とした選択項目の上下位置
        float itemBottom = viewport.InverseTransformPoint(corners[0]).y;
        float itemTop = viewport.InverseTransformPoint(corners[1]).y;

        // 選択項目の表示範囲を保存する
        float targetBottom = itemBottom;
        float targetTop = itemTop;

        // 現在選択している項目の番号を取得する
        int currentIndex = System.Array.IndexOf(selectableItems, item);

        // 移動方向の次の項目も表示範囲に含める
        if(currentIndex >= 0 && direction != 0)
        {
            int nextIndex = currentIndex + direction;

            // 配列の範囲内にある場合のみ処理する
            if(nextIndex >= 0 && nextIndex < selectableItems.Length)
            {
                Selectable nextItem = selectableItems[nextIndex];

                // 次の項目が操作可能か確認する
                if(nextItem != null &&
                    nextItem.IsActive() &&
                    nextItem.IsInteractable())
                {
                    RectTransform nextRect = nextItem.GetComponent<RectTransform>();

                    // Content内の項目のみ対象とする
                    if(nextRect != null && nextRect.IsChildOf(content))
                    {
                        nextRect.GetWorldCorners(corners);

                        float nextBottom = viewport.InverseTransformPoint(corners[0]).y;

                        float nextTop = viewport.InverseTransformPoint(corners[1]).y;

                        // 選択項目と次の項目の両方を含む範囲を取得する
                        targetBottom = Mathf.Min(itemBottom, nextBottom);
                        targetTop = Mathf.Max(itemTop, nextTop);
                    }
                }
            }
        }

        // 2項目が同時に収まらない場合は選択項目を優先する
        if(targetTop - targetBottom > viewport.rect.height)
        {
            targetBottom = itemBottom;
            targetTop = itemTop;
        }

        // Contentの高さからスクロール可能な距離を計算する
        content.GetWorldCorners(corners);

        float contentBottom = viewport.InverseTransformPoint(corners[0]).y;
        float contentTop = viewport.InverseTransformPoint(corners[1]).y;

        float scrollableHeight = (contentTop - contentBottom) - viewport.rect.height;

        // スクロールする必要がない場合は終了する
        if(scrollableHeight <= 0f)
        {
            return;
        }

        // Viewportの上下に余白を設けた表示範囲を計算する
        float visibleTop = viewport.rect.yMax - scrollPadding;
        float visibleBottom = viewport.rect.yMin + scrollPadding;

        float offset = 0f;

        // 上側の余白が不足している場合
        if (targetTop > visibleTop)
        {
            offset = targetTop - visibleTop;
        }
        // 下側の余白が不足している場合
        else if (targetBottom < visibleBottom)
        {
            offset = targetBottom - visibleBottom;
        }

        // 表示範囲内であればスクロールしない
        if (Mathf.Approximately(offset, 0f))
        {
            return;
        }

        // 慣性によるスクロールを停止する
        scrollRect.StopMovement();

        // 次の項目まで見える位置にスクロールする
        scrollRect.verticalNormalizedPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition + offset / scrollableHeight);
    }
    #endregion
}