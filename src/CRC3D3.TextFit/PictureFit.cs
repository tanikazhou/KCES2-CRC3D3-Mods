using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace CRC3D3.TextFit;

/// <summary>Widens label pictures to their sprite aspect, so a wider replacement picture keeps its letter size.</summary>
/// <remarks>
/// <para>Label pictures are Simple <see cref="Image"/>s with a fixed rect of source sprite size. A wider replacement sprite
/// (e.g. a translated label) is squeezed into that rect. Fit sets rect width to rect height x sprite aspect,
/// in the grow direction of the sprite (keep left edge, or keep center), up to the free space of the layout.</para>
/// <para>Watches sprite assignment on <see cref="Image"/>: <see cref="Image.sprite"/> setter and <c>OnEnable</c>, where replacement
/// plugins also swap sprites. Per call: one table lookup per sprite object; sprite name is read once per sprite object.
/// Fit is queued to next canvas render, once per image.</para>
/// <para>Listed sprites always get their own aspect: replacement labels can be only a few px wider (Lust 42 -> 45 px).
/// Rect only grows; a source sprite whose aspect differs slightly from its rect gets at most a few px, without distortion.
/// A listed image that gets an unlisted sprite gets its source width back.</para>
/// </remarks>
internal static class PictureFit
{
    /// <summary>Label pictures listed in <see cref="_rules"/>.</summary>
    internal static readonly Box Box = new("Pictures", "WidenLabels", "sprite width",
        "Widens label pictures (e.g. Masochism, Heroine Body Sensitivity, Ingredients tab) to the aspect of the loaded picture, " +
        "so a wider picture keeps its letter size. Off: a wider picture is squeezed into the source size.");

    /// <remarks>Width difference below this counts as same, px.</remarks>
    private const float Same = 0.5f;

    /// <remarks>Free space kept at layout edge, px.</remarks>
    private const float Margin = 4f;

    private const string Gauge = "Gauge";

    private static readonly Rule _none = new(Grow.Right, null);
    private static readonly Rule _right = new(Grow.Right, null);
    private static readonly Rule _rightToGauge = new(Grow.Right, Gauge);
    private static readonly Rule _center = new(Grow.Center, null);

    /// <remarks>Sprite name -> grow rule. Names are source sprite names; replacement sprites keep them.</remarks>
    private static readonly Dictionary<string, Rule> _rules = new(StringComparer.Ordinal)
    {
        ["romsys_status_bond"] = _rightToGauge,
        ["romsys_status_excit"] = _rightToGauge,
        ["romsys_status_lust"] = _rightToGauge,
        ["romsys_status_service"] = _rightToGauge,
        ["romsys_status_perv"] = _rightToGauge,
        ["romsys_status_masochist"] = _rightToGauge,
        ["hrsta_romanp_service"] = _right,
        ["hrsta_romanp_perv"] = _right,
        ["hrsta_romanp_m"] = _right,
        ["hrsta_romanp_nipple"] = _right,
        ["hrsta_romanp_pussy"] = _right,
        ["hrsta_romanp_tits"] = _right,
        ["hrsta_romanp_ut"] = _right,
        ["hrsta_romanp_throat"] = _right,
        ["hrsta_romanp_vagina"] = _right,
        ["edit_status_item_appearance"] = _right,
        ["edit_status_item_datealignment"] = _right,
        ["edit_status_item_firstname"] = _right,
        ["edit_status_item_lastname"] = _right,
        ["edit_status_item_job"] = _right,
        ["edit_status_item_personality"] = _right,
        ["edit_status_item_sexexp"] = _right,
        ["status_personal_item_looks"] = _right,
        ["status_personal_item_job"] = _right,
        ["status_personal_item_exp"] = _right,
        ["status_personal_item_sexualexp"] = _right,
        ["status_param_firstname"] = _right,
        ["status_param_lastname"] = _right,
        ["romsys_sens_title"] = _center,
        ["romsys_option_title"] = _center,
        ["romsys_token_title_love"] = _center,
        ["romsys_speed_title"] = _center,
        ["main_cook_button_material"] = _center,
        ["sns_word_alert"] = _center,
        ["sns_word_history"] = _center,
        ["drone_top_button_take"] = _center,
        ["photo_button_shoot01"] = _center,
        ["photo_button_shoot02"] = _center,
        ["prizes_button_capsule"] = _center,
        ["prizes_button_exchange"] = _center,
    };

    private static readonly ConditionalWeakTable<Sprite, Rule> _bySprite = new();
    private static readonly ConditionalWeakTable<Image, Label> _labels = new();

    private enum Grow
    {
        Right,
        Center,
    }

    /// <summary>Queues fit if image shows a listed sprite, or showed one before.</summary>
    /// <remarks>Runs on every sprite assignment and image enable in CRC3D3: keep cheap.</remarks>
    internal static void OnSprite(Image image)
    {
        Sprite sprite = image.sprite;
        // Managed null check only: hot path; destroyed sprites are handled in RuleOf.
        Rule rule = ReferenceEquals(sprite, null) ? _none : RuleOf(sprite);
        if (rule != _none)
        {
            _labels.GetValue(image, i => new Label(i)).Queue();
        }
        else if (_labels.TryGetValue(image, out Label label))
        {
            label.Queue();
        }
    }

    private static Rule RuleOf(Sprite sprite)
    {
        if (_bySprite.TryGetValue(sprite, out Rule rule))
        {
            return rule;
        }

        if (sprite == null)
        {
            _bySprite.Add(sprite, _none);
            return _none;
        }

        rule = _rules.TryGetValue(sprite.name, out Rule listed) ? listed : _none;
        _bySprite.Add(sprite, rule);
        return rule;
    }

    /// <remarks>Postfixes: replacement plugins swap sprite in setter prefix or <c>OnEnable</c> postfix; setter postfix sees final sprite.</remarks>
    internal static class Hooks
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Image), nameof(Image.sprite), MethodType.Setter)]
        private static void BeforeSpriteSet(Image __instance, out Sprite __state) => __state = __instance.sprite;

        /// <remarks>Skips assignments that change nothing: some gauges assign same sprite each tick.</remarks>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Image), nameof(Image.sprite), MethodType.Setter)]
        private static void AfterSpriteSet(Image __instance, Sprite __state)
        {
            if (!ReferenceEquals(__state, __instance.sprite))
            {
                Watch(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(Image), "OnEnable")]
        private static void AfterEnable(Image __instance) => Watch(__instance);

        private static void Watch(Image image)
        {
            if (Plugin.Guard.IsOff(Box.Feature))
            {
                return;
            }

            try
            {
                OnSprite(image);
            }
            catch (Exception e)
            {
                Plugin.Guard.Fail(Box.Feature, e);
            }
        }
    }

    private sealed class Rule
    {
        public Rule(Grow grow, string stopAt)
        {
            Direction = grow;
            StopAt = stopAt;
        }

        public Grow Direction { get; }

        /// <summary>Sibling whose left edge ends free space, or <see langword="null"/> for parent edge.</summary>
        public string StopAt { get; }
    }

    private sealed class Label : Box.IDetail
    {
        private readonly Image _image;
        private readonly float _baseWidth;
        private readonly float _baseSizeX;
        private readonly float _basePositionX;
        private readonly Action _fit;
        private bool _queued;
        private float _lastWidth;
        private float _lastAspectWidth;
        private Grow _lastDirection;

        public Label(Image image)
        {
            _image = image;
            RectTransform rect = image.rectTransform;
            _baseWidth = rect.rect.width;
            _baseSizeX = rect.sizeDelta.x;
            _basePositionX = rect.anchoredPosition.x;
            _fit = () =>
            {
                _queued = false;
                if (_image != null)
                {
                    Box.Run(Fit, Restore);
                }
            };
        }

        public void Queue()
        {
            if (_queued)
            {
                return;
            }

            _queued = true;
            Refit.Queue(_fit);
        }

        public string Describe()
        {
            Sprite sprite = _image == null ? null : _image.sprite;
            string name = sprite == null ? "no sprite" : $"{sprite.name} {sprite.rect.width}x{sprite.rect.height}";
            return $"{name} ({_lastDirection}): {_baseWidth} -> {_lastWidth} px (sprite aspect {_lastAspectWidth} px)";
        }

        private static float Room(RectTransform rect, Rule rule, float left, float baseWidth)
        {
            if (rect.parent is not RectTransform parent)
            {
                return float.MaxValue;
            }

            Rect bounds = parent.rect;
            if (rule.Direction == Grow.Center)
            {
                float center = left + (baseWidth / 2f);
                return 2f * (Math.Min(center - bounds.xMin, bounds.xMax - center) - Margin);
            }

            float right = bounds.xMax;
            if (rule.StopAt != null && parent.Find(rule.StopAt) is RectTransform stop)
            {
                right = stop.localPosition.x - (stop.pivot.x * stop.rect.width);
            }

            return right - Margin - left;
        }

        /// <remarks>Writes only changed values: each write marks canvas for rebuild.</remarks>
        private static void Set(RectTransform rect, float sizeX, float positionX)
        {
            if (Math.Abs(rect.sizeDelta.x - sizeX) > 0.01f)
            {
                rect.sizeDelta = new Vector2(sizeX, rect.sizeDelta.y);
            }

            if (Math.Abs(rect.anchoredPosition.x - positionX) > 0.01f)
            {
                rect.anchoredPosition = new Vector2(positionX, rect.anchoredPosition.y);
            }
        }

        /// <remarks>Target from source values; unlisted sprite = source width.</remarks>
        private Box.Result Fit()
        {
            RectTransform rect = _image.rectTransform;
            Sprite sprite = _image.sprite;
            Rule rule = sprite == null ? _none : RuleOf(sprite);
            float width = _baseWidth;
            float aspectWidth = _baseWidth;
            float anchor = 0f;
            if (rule != _none && sprite.rect.height > 0f)
            {
                aspectWidth = rect.rect.height * sprite.rect.width / sprite.rect.height;
                anchor = rule.Direction == Grow.Center ? 0.5f : 0f;
                if (aspectWidth > _baseWidth + Same)
                {
                    float left = rect.localPosition.x - (rect.anchoredPosition.x - _basePositionX) - (rect.pivot.x * _baseWidth);
                    width = Math.Max(_baseWidth, Math.Min(aspectWidth, Room(rect, rule, left, _baseWidth)));
                }
            }

            float delta = width - _baseWidth;
            Set(rect, _baseSizeX + delta, _basePositionX + (delta * (rect.pivot.x - anchor)));
            _lastWidth = width;
            _lastAspectWidth = aspectWidth;
            _lastDirection = rule.Direction;
            return new Box.Result(delta > 0f, width >= aspectWidth - Same, this);
        }

        private void Restore()
        {
            if (_image != null)
            {
                Set(_image.rectTransform, _baseSizeX, _basePositionX);
            }
        }
    }
}
