using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// ボタンにカーソルが重なったときに説明文を表示する
/// </summary>
public class ButtonTooltip : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler
{
    [Header("ツールチップ設定")]
    [SerializeField] private GameObject tooltip; // 説明文を表示するオブジェクト

    private void Start()
    {
        // 初期状態では非表示
        tooltip.SetActive(false);
    }

    /// <summary>
    /// カーソルがボタンに重なったとき
    /// </summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        // ツールチップを表示
        tooltip.SetActive(true);
    }

    /// <summary>
    /// カーソルがボタンから離れたとき
    /// </summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        // ツールチップを非表示
        tooltip.SetActive(false);
    }

    private void OnDisable()
    {
        // ボタンが無効化された場合も非表示
        if (tooltip != null)
        {
            tooltip.SetActive(false);
        }
    }
}