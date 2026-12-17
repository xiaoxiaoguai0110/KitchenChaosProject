using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A presentation-only treatment of the scene HUD. Gameplay stays on the existing
// OrderListUI, RecipeUI, GameClockUI and InteractionPromptUI subscriptions.
internal static class CozyGameplayHudStyle
{
    private static readonly Color Cream = new Color32(255, 244, 221, 255);
    private static readonly Color Edge = new Color32(204, 163, 117, 255);
    private static readonly Color Cocoa = new Color32(66, 42, 34, 255);
    private static readonly Color Sage = new Color32(76, 110, 82, 255);
    private static readonly Color Brick = new Color32(172, 81, 64, 255);
    private static readonly Color Honey = new Color32(241, 222, 185, 255);
    private static readonly Color Gold = new Color32(245, 191, 97, 255);
    private static Sprite roundRect;
    private static readonly Dictionary<int, Sprite> dishes = new Dictionary<int, Sprite>();

    internal static bool Applies(Component owner) =>
        owner != null && owner.gameObject.scene.name == "2-GameScene";

    internal static string ShortKey(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) return label;
        const string badgeEnd = "</color>";
        int b = label.IndexOf(badgeEnd, System.StringComparison.Ordinal);
        if (label.StartsWith("<color=", System.StringComparison.Ordinal) && b >= 0)
            label = label.Substring(b + badgeEnd.Length).TrimStart();
        const string keyboard = " [Keyboard]";
        if (label.EndsWith(keyboard, System.StringComparison.Ordinal))
            label = label.Substring(0, label.Length - keyboard.Length).TrimEnd();
        return label == "Escape" ? "Esc" : label;
    }

    internal static float OrderRow(Transform parent, Transform cards)
    {
        RectTransform parentRect = (RectTransform)parent;
        RectTransform row = (RectTransform)cards;
        if (parentRect.GetComponent<Image>() is Image background) background.enabled = false;
        foreach (Transform child in parentRect)
        {
            if (child != row) child.gameObject.SetActive(false);
        }
        Place(parentRect, new Vector2(0, 1), new Vector2(0, 1),
            new Vector2(38, -38), new Vector2(742, 168));
        Place(row, new Vector2(0, 1), new Vector2(0, 1),
            Vector2.zero, new Vector2(742, 168));
        if (row.GetComponent<HorizontalLayoutGroup>() is HorizontalLayoutGroup group)
        {
            group.padding = new RectOffset(0, 0, 0, 0);
            group.spacing = 10;
            group.childAlignment = TextAnchor.UpperLeft;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
        }
        return MaxOrderWidth(parentRect);
    }

    internal static float MaxOrderWidth(RectTransform parentRect)
    {
        // Leave the center capsule and its breathing room clear, including at 4:3.
        return parentRect.parent is RectTransform canvas
            ? Mathf.Max(1f, canvas.rect.width * .5f - 230f)
            : 742f;
    }

    internal static void Ticket(RectTransform card, TextMeshProUGUI name,
        Transform ingredientList, RecipeSO recipe)
    {
        const float width = 140;
        const float height = 165;
        var ext = card.GetComponent<LayoutElement>() ?? card.gameObject.AddComponent<LayoutElement>();
        ext.minWidth = ext.preferredWidth = width;
        ext.minHeight = ext.preferredHeight = height;
        ext.flexibleWidth = ext.flexibleHeight = 0;
        if (card.GetComponent<Image>() is Image border) MakePaper(border, Edge);
        Paint(card, "Cream card face", Cream);
        if (card.Find("Cream card face")?.GetComponent<RectTransform>() is RectTransform face)
            Inset(face, 3);
        Hide(card, "Accent");
        StyleText(name, 23, 15, Cocoa);
        Place(name.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -103), new Vector2(128, 27));
        if (ingredientList is RectTransform ingredients)
        {
            Place(ingredients, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -132), new Vector2(126, 33));
            if (ingredients.GetComponent<GridLayoutGroup>() is GridLayoutGroup grid)
            {
                grid.padding = new RectOffset(0, 0, 0, 0);
                grid.cellSize = new Vector2(22, 20);
                grid.spacing = new Vector2(3, 1);
                grid.childAlignment = TextAnchor.UpperCenter;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 5;
            }
        }

        // The current game exposes round time only, not per-order expirations.
        // Keep the original live round-time bar and its actual data source.
        var track = card.Find("Recipe round-time track") as RectTransform;
        if (track != null)
        {
            Place(track, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(0, -13), new Vector2(112, 7));
            if (track.GetComponent<Image>() is Image trackImage) MakePaper(trackImage, Honey);
            var fill = track.Find("Round time green fill")?.GetComponent<Image>();
            if (fill != null) fill.color = Sage; // Keep Image.Type.Filled.
        }

        var art = new GameObject("Dish silhouette", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var artRect = (RectTransform)art.transform;
        artRect.SetParent(card, false);
        Place(artRect, new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -27), new Vector2(94, 70));
        var artImage = art.GetComponent<Image>();
        artImage.sprite = DishSprite(recipe);
        artImage.preserveAspect = true;
        artImage.raycastTarget = false;
    }

    internal static void Clock(RectTransform rect, TextMeshProUGUI time, Image fill)
    {
        Place(rect, new Vector2(.5f, 1), new Vector2(.5f, 1),
            new Vector2(0, -38), new Vector2(314, 82));
        Hide(rect, "ClockCaption");
        if (rect.Find("Background") is Transform bg)
        {
            if (bg.GetComponent<Image>() is Image border) MakePaper(border, Brick);
            Paint(bg, "Cream timer face", Cream);
            if (bg.Find("Cream timer face")?.GetComponent<RectTransform>() is RectTransform face)
                Inset(face, 4);
        }
        if (fill != null) fill.enabled = false;  // Keep driver; displayed timer is authoritative.
        if (rect.Find("Timer mark") is RectTransform icon)
        {
            Place(icon, new Vector2(0, .5f), new Vector2(.5f, .5f),
                new Vector2(46, 0), new Vector2(39, 39));
            if (icon.GetComponent<Image>() is Image mark) mark.color = Brick;
        }
        StyleText(time, 49, 30, Cocoa);
        Place(time.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(25, 0), new Vector2(179, 62));
    }

    internal static void Score(RectTransform rect, TextMeshProUGUI score)
    {
        Place(rect, new Vector2(1, 1), new Vector2(1, 1),
            new Vector2(-38, -38), new Vector2(222, 82));
        if (rect.GetComponent<Image>() is Image rim) MakePaper(rim, Cream);
        Paint(rect, "Sage face", Sage);
        if (rect.Find("Sage face")?.GetComponent<RectTransform>() is RectTransform face)
            Inset(face, 4);
        if (rect.Find("Score star") is RectTransform icon)
        {
            Place(icon, new Vector2(0, .5f), new Vector2(.5f, .5f),
                new Vector2(41, 0), new Vector2(37, 37));
            if (icon.GetComponent<Image>() is Image marker) marker.color = Gold;
        }
        StyleText(score, 46, 23, Cream);
        Place(score.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(25, 0), new Vector2(128, 58));
    }

    internal static void Prompts(int playerIndex, GameObject prompt, TextMeshProUGUI text,
        GameObject feedback, TextMeshProUGUI feedbackText)
    {
        bool split = GameModeSelection.Current == GameMode.LocalMultiplayer;
        float x = split ? (playerIndex == 0 ? -181 : 181) : 0;
        if (prompt != null)
        {
            if (prompt.GetComponent<Image>() is Image background) MakePaper(background, Cream);
            Place((RectTransform)prompt.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(x, 38), new Vector2(336, 46));
        }
        if (feedback != null)
        {
            if (feedback.GetComponent<Image>() is Image background) MakePaper(background, Cream);
            Place((RectTransform)feedback.transform, new Vector2(.5f, 0), new Vector2(.5f, 0),
                new Vector2(x, 96), new Vector2(336, 46));
        }
        if (text != null) StyleText(text, 21, 13, Cocoa);
        if (feedbackText != null) StyleText(feedbackText, 20, 13, Brick);
    }

    private static void StyleText(TextMeshProUGUI text, float max, float min, Color color)
    {
        text.color = color;
        text.fontStyle = FontStyles.Bold;
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
        text.alignment = TextAlignmentOptions.Center;
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
    }

    private static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    private static void Inset(RectTransform rect, float margin)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = Vector2.one * -margin;
    }

    private static void Hide(Transform root, string name)
    {
        if (root.Find(name) is Transform t) t.gameObject.SetActive(false);
    }

    private static void Paint(Transform root, string name, Color color)
    {
        if (root.Find(name)?.GetComponent<Image>() is Image image) MakePaper(image, color);
    }

    private static void MakePaper(Image image, Color color)
    {
        if (roundRect == null)
        {
            const int size = 64;
            const float radius = 25f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                var q = new Vector2(Mathf.Abs(x - 31.5f) - (32 - radius),
                                    Mathf.Abs(y - 31.5f) - (32 - radius));
                float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude - radius;
                pixels[y * size + x] = new Color32(255, 255, 255,
                    (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(-d + .5f)));
            }
            roundRect = Sprite.Create(MakeTexture(size, size, pixels), new Rect(0, 0, size, size),
                new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(26, 26, 26, 26));
            roundRect.hideFlags = HideFlags.HideAndDontSave;
        }
        image.sprite = roundRect;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1.25f;
        image.color = color;
        image.raycastTarget = false;
    }

    private static Texture2D MakeTexture(int width, int height, Color32[] pixels)
    {
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.HideAndDontSave;
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return tex;
    }

    private static Sprite DishSprite(RecipeSO recipe)
    {
        bool bread = false, cheese = false, meat = false, leaves = false;
        foreach (KitchenObjectSO item in recipe.kitchenObjectSOList)
        {
            if (item == null) continue;
            string name = (item.name + item.objectName).ToLowerInvariant();
            bread |= name.Contains("bread") || name.Contains("\u9762\u5305");
            cheese |= name.Contains("cheese") || name.Contains("\u829d\u58eb");
            meat |= name.Contains("patty") || name.Contains("\u8089\u997c");
            leaves |= name.Contains("cabbage") || name.Contains("lettuce")
                || name.Contains("\u751f\u83dc");
        }

        int key = bread || meat ? (1 | (cheese ? 2 : 0) | (leaves ? 4 : 0)) : 0;
        if (dishes.TryGetValue(key, out Sprite cached) && cached != null) return cached;
        const int width = 128, height = 96;
        var pixels = new Color32[width * height];
        Color32 cream = new Color32(251, 230, 185, 255);
        Color32 brown = new Color32(122, 74, 46, 255);
        Color32 bun = new Color32(231, 163, 89, 255);
        Color32 bunEdge = new Color32(190, 111, 57, 255);
        Color32 lettuce = new Color32(132, 164, 91, 255);
        Color32 saladGreen = new Color32(106, 147, 75, 255);
        Color32 tomato = new Color32(189, 98, 71, 255);
        Color32 cheeseColor = new Color32(239, 193, 88, 255);
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            Color32 c = default;
            if (key != 0)
            {
                if (Ellipse(x, y, 64, 30, 52, 17)) c = bunEdge;
                if (Ellipse(x, y, 64, 34, 49, 16)) c = bun;
                if (Ellipse(x, y, 64, 44, 49, 11)) c = brown;
                if (leaves && Ellipse(x, y, 64, 52, 50, 5)) c = lettuce;
                if (cheese && y >= 45 && y <= 52 && x >= 20 && x <= 107 &&
                    (y >= 48 || x >= 56 && x <= 80)) c = cheeseColor;
                if (y >= 51 && Ellipse(x, y, 64, 53, 52, 31)) c = bunEdge;
                if (y >= 55 && Ellipse(x, y, 64, 55, 48, 26)) c = bun;
                if (Ellipse(x, y, 40, 66, 3, 1.5f) ||
                    Ellipse(x, y, 56, 73, 3, 1.5f) ||
                    Ellipse(x, y, 70, 68, 3, 1.5f) ||
                    Ellipse(x, y, 84, 73, 3, 1.5f) ||
                    Ellipse(x, y, 92, 61, 3, 1.5f)) c = cream;
            }
            else
            {
                if (Ellipse(x, y, 64, 49, 50, 22)) c = lettuce;
                if (Ellipse(x, y, 39, 62, 16, 15) ||
                    Ellipse(x, y, 78, 66, 16, 16)) c = saladGreen;
                if (Ellipse(x, y, 62, 71, 14, 13) ||
                    Ellipse(x, y, 92, 59, 12, 13)) c = lettuce;
                if (Ellipse(x, y, 49, 55, 10, 8) ||
                    Ellipse(x, y, 81, 51, 9, 8)) c = tomato;
                if (y <= 48 && Ellipse(x, y, 64, 49, 52, 34)) c = new Color32(195, 154, 105, 255);
                if (y <= 44 && Ellipse(x, y, 64, 50, 48, 31)) c = cream;
            }
            pixels[y * width + x] = c;
        }
        Sprite sprite = Sprite.Create(MakeTexture(width, height, pixels), new Rect(0, 0, width, height),
            new Vector2(.5f, .5f));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        dishes[key] = sprite;
        return sprite;
    }

    private static bool Ellipse(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }
}

