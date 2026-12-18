using UnityEngine;

public class WorldHPBarFollower : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Canvas canvas;

    [Header("座標変換に使用するカメラ")]
    [SerializeField] private Camera targetCamera;

    [Header("足元からの位置調整")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, -0.5f, 0f);

    private RectTransform rectTransform;
    private RectTransform canvasRect;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (canvas != null)
        {
            canvasRect = canvas.GetComponent<RectTransform>();
        }

        // カメラが未設定ならMain Cameraを使用
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void LateUpdate()
    {
        if (!isVisible) return;

        if (target == null || canvas == null || targetCamera == null)
            return;

        // Playerのワールド座標をスクリーン座標に変換
        Vector3 screenPosition = targetCamera.WorldToScreenPoint(
            target.position + worldOffset
        );

        // カメラの後ろにいる場合は表示しない
        if (screenPosition.z < 0f)
        {
            rectTransform.gameObject.SetActive(false);
            return;
        }

        // Canvasの種類に応じて変換用カメラを切り替える
        Camera uiCamera = null;

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            uiCamera = canvas.worldCamera;

            if (uiCamera == null)
            {
                uiCamera = targetCamera;
            }
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPosition,
            uiCamera,
            out Vector2 localPosition
        );

        rectTransform.localPosition = localPosition;

        Debug.Log(
    $"Target: {target.name}\n" +
    $"Target Position: {target.position}\n" +
    $"Camera Position: {targetCamera.transform.position}\n" +
    $"Camera WorldToViewport: {targetCamera.WorldToViewportPoint(target.position)}"
);


        // Canvas基準の座標をワールド座標に変換してから、親基準の座標に変換
        rectTransform.position = canvasRect.TransformPoint(localPosition);
    }

    private bool isVisible = true;

    public void SetVisible(bool visible)
    {
        isVisible = visible;
        rectTransform.gameObject.SetActive(visible);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }
}