using System.Collections.Generic;
using UnityEngine;

public class OrderListUI : MonoBehaviour
{
    [SerializeField] private Transform recipeParent;
    [SerializeField] private RecipeUI recipeUITemplate;
    [SerializeField, Min(0f)] private float maxOrderRowWidth;
    private OrderManager subscribedOrderManager;
    private bool cozy;
    private float cozyWidth = -1f;

    private void Start()
    {
        cozy = CozyGameplayHudStyle.Applies(this);
        if (cozy) maxOrderRowWidth = CozyGameplayHudStyle.OrderRow(transform, recipeParent);
        recipeUITemplate.gameObject.SetActive(false);
        SubscribeToOrderManager();
        UpdateUI();
    }

    private void OnEnable()
    {
        SubscribeToOrderManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromOrderManager();
    }

    private void SubscribeToOrderManager()
    {
        if (subscribedOrderManager != null || OrderManager.Instance == null)
            return;

        subscribedOrderManager = OrderManager.Instance;
        subscribedOrderManager.OnRecipeSpawned += OrderManager_OnRecipeSpawned;
        subscribedOrderManager.OnRecipeSuccessed += OrderManger_OnRecipeSuccessed;
    }

    private void UnsubscribeFromOrderManager()
    {
        if (subscribedOrderManager == null)
            return;

        subscribedOrderManager.OnRecipeSpawned -= OrderManager_OnRecipeSpawned;
        subscribedOrderManager.OnRecipeSuccessed -= OrderManger_OnRecipeSuccessed;
        subscribedOrderManager = null;
    }

    private void OrderManger_OnRecipeSuccessed(object sender, System.EventArgs e)
    {
        UpdateUI();
    }

    private void OrderManager_OnRecipeSpawned(object sender, System.EventArgs e)
    {
        UpdateUI();
    }

    private void UpdateUI()
    {
        List<Transform> toDestroy = new List<Transform>();
        foreach (Transform child in recipeParent)
        {
            if (child != recipeUITemplate.transform)
                toDestroy.Add(child);
        }
        foreach (Transform child in toDestroy)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        OrderManager orderManager = subscribedOrderManager != null
            ? subscribedOrderManager
            : OrderManager.Instance;
        if (orderManager == null)
            return;

        List<RecipeSO> recipeSOList = orderManager.GetOrderList();
        foreach (RecipeSO recipeSO in recipeSOList)
        {
            // 模板保留在层级中并保持隐藏，每份真实订单都从它复制，便于统一调整卡片样式。
            RecipeUI recipeUI = Instantiate(recipeUITemplate, recipeParent);
            recipeUI.gameObject.SetActive(true);
            recipeUI.UpdateUI(recipeSO);
        }
        FitOrderRow();
    }

    private void LateUpdate()
    {
        if (!cozy || transform is not RectTransform rect) return;
        float width = CozyGameplayHudStyle.MaxOrderWidth(rect);
        if (Mathf.Approximately(width, cozyWidth)) return;
        cozyWidth = maxOrderRowWidth = width;
        FitOrderRow();
    }

    private void FitOrderRow()
    {
        if (maxOrderRowWidth <= 0f || recipeParent is not RectTransform row)
            return;

        // 布局完成后量出实际宽度。整排等比缩小，避免订单多时挤进计时器。
        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(row);
        var corners = new Vector3[4];
        float rightEdge = 0f;
        foreach (Transform child in row)
        {
            if (!child.gameObject.activeSelf || child is not RectTransform card) continue;
            card.GetWorldCorners(corners);
            rightEdge = Mathf.Max(rightEdge, row.InverseTransformPoint(corners[2]).x);
        }
        float scale = rightEdge > 0f ? Mathf.Min(1f, maxOrderRowWidth / rightEdge) : 1f;
        row.localScale = new Vector3(scale, scale, 1f);
    }
}
