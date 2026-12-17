using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// 教学只接管本场景 P1 的交互分发。移动、选台、切配、烹饪、配方验收仍走原游戏。
[DefaultExecutionOrder(-200)]
[RequireComponent(typeof(KitchenTutorialUI))]
public sealed class KitchenTutorial : MonoBehaviour
{
    const string SceneName = "3-Tutorial";
    [Header("练习站点")]
    public Transform goal;
    public ContainerCounter tomatoes, patties, bread;
    public CuttingCounter board;
    public StoveCounter stove;
    public TrashCounter bin;
    public ClearCounter worktop;
    public PlatesCounter plates;
    public DeliveryCounter delivery;
    [Header("与正式局共用的配方")]
    public CuttingRecipeListSO cutting;
    public FryingRecipeListSO frying, burning;
    public RecipeSO burger;

    enum Beat { Move, Tomato, Place, Cut, Raw, Heat, Wait, Take, Burnt, Discard,
                SetDown, Plate, Collect, RestPlate, Bread, Combine, Lift, Serve }
    enum Page { Welcome, Play, Pause, Complete, Leaving }
    Page page;
    Beat beat;
    BaseCounter target;
    Player cook;
    GameInput input;
    GameManager game;
    OrderManager orders;
    KitchenTutorialUI ui;
    CuttingRecipe slice;
    FryingRecipe fry, burn;
    int cuts;
    string useKey, cutKey, moveKeys, notice;
    float noticeUntil;

    // 在“单人模式”内增加明确入口，不弹窗拦截老玩家，也不改变联机大厅。
    public static void AddMenuEntry(Button template)
    {
        if (!Application.CanStreamedLevelBeLoaded(SceneName)) return;
        var card = (RectTransform)template.transform.parent;
        if (card.Find("TutorialButton")) return;
        var size = new Vector2(0, 116);
        card.sizeDelta += size;
        if (card.parent.Find("SinglePlayerCardShadow") is RectTransform shadow)
            shadow.sizeDelta += size;
        var button = Instantiate(template, card);
        button.name = "TutorialButton";
        button.onClick = new Button.ButtonClickedEvent();
        ((RectTransform)button.transform).anchoredPosition -= size;
        foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.name == "Title") text.text = "新手引导";
            if (text.name == "Subtitle") text.text = "练习制作第一份汉堡";
        }
        button.onClick.AddListener(() => {
            GameModeSelection.Select(GameMode.SinglePlayer);
            SceneManager.LoadScene(SceneName);
        });
    }

    // 从编辑器直接运行本场景时，也要在 GameInput、GameManager 初始化之前固定为单人。
    void Awake() => GameModeSelection.Select(GameMode.SinglePlayer);

    void Start()
    {
        cook = Player.Instance;
        game = GameManager.Instance;
        orders = OrderManager.Instance;
        input = GameInput.Instance;
        ui = GetComponent<KitchenTutorialUI>();
        game.BeginPractice();
        orders.enabled = false; // 只保留配方校验；不随机刷单，也没有倒计时。
        orders.GetOrderList().Add(burger);
        cutting.TryGetCuttingRecipe(tomatoes.KitchenObjectSO, out slice);
        frying.TryGetFryingRecipe(patties.KitchenObjectSO, out fry);
        burning.TryGetFryingRecipe(fry.output, out burn);
        cook.PracticeInteraction = Act;
        input.OnPauseAction += OnPause;
        input.OnBindingDisplayChanged += ReadKeys;
        stove.OnFeedback += OnHeatChanged;
        ReadKeys(null, null);
        ui.OnStart = Begin;
        ui.OnPause = Pause;
        ui.OnResume = Resume;
        ui.OnExit = () => Leave(Loader.Scene.GameMenuScene);
        ui.OnPlay = () => Leave(Loader.Scene.GameScene);
        ui.OnReplay = () => {
            if (page != Page.Complete) return;
            page = Page.Leaving;
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneName);
        };
        ui.ShowWelcome();
    }

    void OnDestroy()
    {
        if (cook) cook.PracticeInteraction = null;
        if (input)
        {
            input.OnPauseAction -= OnPause;
            input.OnBindingDisplayChanged -= ReadKeys;
        }
        if (stove) stove.OnFeedback -= OnHeatChanged;
    }

    string KeyName(GameInput.BindingType type)
    {
        var text = input.GetBindingDisplayString(type);
        int badgeEnd = text.LastIndexOf('>');
        // Input System 会附加 [Keyboard] 等设备名，小键帽只显示用户实际绑定的键。
        string key = text.Substring(badgeEnd + 1).Trim();
        int device = key.IndexOf(" [", StringComparison.Ordinal);
        return device > 0 ? key.Substring(0, device) : key;
    }

    void ReadKeys(object sender, GameInput.PlayerActionEventArgs args)
    {
        if (args != null && args.PlayerIndex != 0) return;
        useKey = KeyName(GameInput.BindingType.Interact);
        cutKey = KeyName(GameInput.BindingType.Operate);
        string up = KeyName(GameInput.BindingType.Up);
        moveKeys = up.StartsWith("LS-") ? "左摇杆" :
            string.Join("  ", up, KeyName(GameInput.BindingType.Left),
                        KeyName(GameInput.BindingType.Down), KeyName(GameInput.BindingType.Right));
        if (page == Page.Play) Draw();
    }

    void Leave(Loader.Scene scene)
    {
        if (page == Page.Leaving) return;
        page = Page.Leaving;
        GameModeSelection.Select(GameMode.SinglePlayer);
        Loader.Load(scene);
    }

    void Begin()
    {
        if (page != Page.Welcome) return;
        page = Page.Play;
        game.ToggleGame();
        plates.SpawnPlate();
        Next(Beat.Move);
    }

    void OnPause(object sender, EventArgs args)
    {
        if (page == Page.Pause) Resume();
        else Pause();
    }

    void Pause()
    {
        if (page != Page.Play) return;
        page = Page.Pause;
        game.ToggleGame();
        ui.ShowPause();
    }

    void Resume()
    {
        if (page != Page.Pause) return;
        page = Page.Play;
        game.ToggleGame();
        Draw();
    }

    float initialFov;
    Camera lens;
    float lastAspect;

    // 窄屏只扩展竖向视野，避免两侧教学柜台被裁掉。仅调整本场景相机。
    void LateUpdate()
    {
        if (!lens)
        {
            lens = Camera.main;
            if (!lens) return;
            initialFov = lens.fieldOfView;
        }
        if (Mathf.Approximately(lastAspect, lens.aspect)) return;
        lastAspect = lens.aspect;
        float scale = Mathf.Max(1, (16f/9f) / lastAspect);
        lens.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(initialFov * .5f * Mathf.Deg2Rad) * scale) * Mathf.Rad2Deg;
    }

    void Update()
    {
        if (page != Page.Play) return;
        if (notice != null && Time.time >= noticeUntil)
        {
            notice = null;
            Draw();
        }
        if (beat != Beat.Move) return;
        var offset = cook.transform.position - goal.position;
        offset.y = 0;
        if (offset.sqrMagnitude <= .62f * .62f) Next(Beat.Tomato);
    }

    void Next(Beat next)
    {
        beat = next;
        notice = null;
        Draw();
    }

    void Hint(string message)
    {
        notice = message;
        noticeUntil = Time.time + 2.1f;
        Draw();
    }

    // 炉灶本身负责计时和换食材。这里响应真实变化，不再另开一个可能跑偏的计时器。
    void OnHeatChanged(object sender, StoveCounter.StoveFeedbackEventArgs e)
    {
        if (page != Page.Play) return;
        if (e.FeedbackType == StoveCounter.StoveFeedbackType.CookingCompleted && Has(stove, fry.output))
            Next(Beat.Take);
        if (e.FeedbackType == StoveCounter.StoveFeedbackType.BurnWarning && beat == Beat.Take)
            Hint("快拿起肉饼，再等就会烤焦！");
        if (e.FeedbackType == StoveCounter.StoveFeedbackType.Burned && Has(stove, burn.output))
            Next(Beat.Burnt);
    }

    static bool Has(KitchenObjectHolder holder, KitchenObjectSO food) =>
        holder.IsHaveKitchenObject() && holder.GetKitchenObjectSO() == food;

    static PlateKitchenObject PlateOn(KitchenObjectHolder holder) =>
        holder.IsHaveKitchenObject() ? holder.GetKitchenObject().GetComponent<PlateKitchenObject>() : null;

    bool IsBurger(KitchenObjectHolder holder)
    {
        var plate = PlateOn(holder);
        return plate != null && orders.IsPlateMatchingAnyOrder(plate);
    }

    // 验证“按键、目标、结果”三件事：敲对键但没有真正拿到东西时绝不推进。
    void Act(BaseCounter selected, bool operate)
    {
        if (page != Page.Play) return;
        if (beat == Beat.Move) { Hint("先走进地面的金色方框。"); return; }
        if (beat == Beat.Wait) { Hint("等肉饼变成棕色，再拿起来。"); return; }
        if (selected != target) { Hint("走近金框里的柜台，转身面向它。"); return; }
        if (operate != (beat == Beat.Cut))
        {
            Hint(beat == Beat.Cut ? "食材已放好，按 " + cutKey + " 切菜。" : "这一步请按 " + useKey + " 交互。");
            return;
        }
        if (operate)
        {
            if (!board.CanOperate(cook, out var failure)) { Hint(failure); return; }
            notice = null;
            board.InteractOperate(cook);
            cuts++;
            if (Has(board, slice.output)) Next(Beat.Raw);
            else Draw();
            return;
        }
        if (!selected.CanInteract(cook, out var reason)) { Hint(reason); return; }
        if (beat == Beat.Serve && !IsBurger(cook)) { Hint("先在盘中装好面包和熟肉饼。"); return; }
        selected.Interact(cook);
        switch (beat)
        {
            case Beat.Tomato: if (Has(cook, slice.input)) Next(Beat.Place); break;
            case Beat.Place: if (Has(board, slice.input)) Next(Beat.Cut); break;
            case Beat.Raw: if (Has(cook, fry.input)) Next(Beat.Heat); break;
            case Beat.Heat: if (Has(stove, fry.input)) Next(Beat.Wait); break;
            case Beat.Take: if (Has(cook, fry.output)) Next(Beat.SetDown); break;
            case Beat.Burnt: if (Has(cook, burn.output)) Next(Beat.Discard); break;
            case Beat.Discard: if (!cook.IsHaveKitchenObject()) Next(Beat.Raw); break;
            case Beat.SetDown: if (Has(worktop, fry.output)) Next(Beat.Plate); break;
            case Beat.Plate: if (PlateOn(cook)) Next(Beat.Collect); break;
            case Beat.Collect:
                var plate = PlateOn(cook);
                if (plate && plate.GetKitchenObjectSOList().Contains(fry.output)) Next(Beat.RestPlate);
                break;
            case Beat.RestPlate: if (PlateOn(worktop)) Next(Beat.Bread); break;
            case Beat.Bread: if (Has(cook, bread.KitchenObjectSO)) Next(Beat.Combine); break;
            case Beat.Combine: if (IsBurger(worktop)) Next(Beat.Lift); break;
            case Beat.Lift: if (IsBurger(cook)) Next(Beat.Serve); break;
            case Beat.Serve:
                if (!cook.IsHaveKitchenObject() && orders.GetSuccessDeliveryCount() == 1)
                {
                    page = Page.Complete;
                    game.ToggleGame();
                    ui.ShowComplete();
                }
                break;
        }
    }

    void Show(int step, BaseCounter counter, string label, string title, string hint,
              string key = null, float progress = -1)
    {
        target = counter;
        ui.ShowStep(step, title, hint, key ?? useKey, counter ? counter.transform : goal, label, progress, notice);
    }

    void Draw()
    {
        switch (beat)
        {
            case Beat.Move: Show(0, null, "走到这里", "带小熊走进金框", "按住移动键走向目标，松开就会停下。", moveKeys); break;
            case Beat.Tomato: Show(1, tomatoes, "番茄箱", "取一颗番茄", "走近番茄箱，面向箱子按交互键。"); break;
            case Beat.Place: Show(2, board, "切菜台", "把番茄放上砧板", "先放下食材，腾出手才能切菜。"); break;
            case Beat.Cut: Show(2, board, "切菜台", "把番茄切成片", "每按一次切一刀，切好后把番茄留在砧板上。", cutKey, (float)cuts/slice.cuttingCountMax); break;
            case Beat.Raw: Show(3, patties, "生肉饼", "取一块生肉饼", "基础汉堡只需要熟肉饼和面包。先去肉饼箱取料。"); break;
            case Beat.Heat: Show(3, stove, "煎锅", "把肉饼放进煎锅", "面向灶台放下肉饼，留在锅边观察火候。"); break;
            case Beat.Wait: Show(3, stove, "正在煎制", "等肉饼煎熟", "留在锅边。进度条满、肉饼变棕色时就能出锅。", "稍等一下"); break;
            case Beat.Take: Show(3, stove, "现在出锅", "熟了，快拿起肉饼！", "面向灶台立即取出，放久了会烤焦。"); break;
            case Beat.Burnt: Show(3, stove, "取出焦肉饼", "烤焦也没关系", "拿起焦肉饼，丢掉后就能重试，不用重新切番茄。"); break;
            case Beat.Discard: Show(3, bin, "垃圾桶", "丢掉焦肉饼", "对着垃圾桶丢掉它，然后再煎一块。"); break;
            case Beat.SetDown: Show(4, worktop, "备餐台", "先放下熟肉饼", "取盘子需要空手。把肉饼放在这张备餐台上。"); break;
            case Beat.Plate: Show(4, plates, "取盘台", "拿一个空盘", "拿到盘子后，回到刚才的备餐台。"); break;
            case Beat.Collect: Show(4, worktop, "熟肉饼", "把熟肉饼装进盘里", "端着空盘对准熟肉饼，按交互键装盘。"); break;
            case Beat.RestPlate: Show(4, worktop, "备餐台", "把盘子放回原位", "再按一次交互键放下盘子，腾出手来取面包。"); break;
            case Beat.Bread: Show(4, bread, "面包箱", "取一份面包", "去面包箱取面包，盘子留在备餐台上。"); break;
            case Beat.Combine: Show(4, worktop, "备餐台", "给肉饼加上面包", "拿着面包对准盘子，按交互键合成汉堡。"); break;
            case Beat.Lift: Show(5, worktop, "端起汉堡", "端起做好的汉堡", "拿起整盘汉堡，就能去交单了。"); break;
            case Beat.Serve: Show(5, delivery, "出餐台", "交出第一份订单", "面向出餐台的白色箭头，把汉堡交给客人。"); break;
        }
    }
}
