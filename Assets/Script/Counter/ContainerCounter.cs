using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 食材容器柜台
public class ContainerCounter : BaseCounter
{
    [SerializeField] private KitchenObjectSO kitchenObjectSO;
    public KitchenObjectSO KitchenObjectSO => kitchenObjectSO;
    [SerializeField]private ContainerCounterVisual containerCounterVisiual;

    

    public override void Interact(Player player)
    {
        if (player == null || player.IsHaveKitchenObject())
            return;

        if (KitchenGameMultiplayer.IsOnlineSession)
        {
            // 远程客户端发出生成请求时，食材还没生成。由房主直接交到玩家手里，
            // 不要先生成到柜台再立即尝试转移，否则客户端只会看到食材留在柜台。
            KitchenGameMultiplayer.Instance?.TakeIngredientFromContainer(this);
            return;
        }

        CreateKitchenObject(kitchenObjectSO.prefab);
        TransferKitchenObject(this, player);
        PlayOpenVisual();
    }

    public void PlayOpenVisual()
    {
        containerCounterVisiual?.PlayOpen();
    }

    public override bool CanInteract(Player player, out string failureReason)
    {
        if (player.IsHaveKitchenObject())
        {
            failureReason = "双手已占用，请先放下食材";
            return false;
        }

        failureReason = null;
        return true;
    }

    


}
