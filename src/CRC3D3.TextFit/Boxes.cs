using AdvSystem;
using CRC.UI;
using CRC.UI.SNS;
using CRCRomanceSystem;
using HarmonyLib;
using MiniGameMode;
using TMPro;
using UnityEngine;

namespace CRC3D3.TextFit;

/// <summary>CRC3D3 text boxes that fit their text to a line limit, and hooks on methods that fill boxes.</summary>
/// <remarks>Line limits come from prefab placeholder text: two lines in post, comment and choice boxes, one line in trend titles.</remarks>
internal static class Boxes
{
    /// <summary>Choice buttons of story scenes.</summary>
    internal static readonly Box Choice = new("Choices", "ChoiceText", "2 lines",
        "Shrinks choice text that is longer than the two lines of the choice button. Off: longer text is cut.");

    /// <summary>Post text in post list and in opened post.</summary>
    internal static readonly Box PostBody = new("SNS", "PostBody", "2 lines",
        "Shrinks post text that is longer than two lines. Off: line 3 goes under the post picture.");

    /// <summary>Comments under opened post.</summary>
    internal static readonly Box Comment = new("SNS", "Comment", "2 lines",
        "Shrinks comment text that is longer than two lines.");

    /// <summary>Trend titles above trend pictures.</summary>
    internal static readonly Box TrendTitle = new("SNS", "TrendTitle", "1 line",
        "Shrinks trend titles that are longer than one line. Off: line 2 goes under the trend picture.");

    /// <summary>Ingredients title of recipe detail panel.</summary>
    internal static readonly Box IngredientsTitle = new("Cooking", "IngredientsTitle", "one line up to panel edge",
        "Widens the ingredients title of the recipe panel to the right. Off: a long title wraps to two lines.");

    /// <summary>Profile text of player edit status.</summary>
    internal static readonly Box ProfileText = new("Edit", "ProfileText", "box height",
        "Shrinks the player profile text that is longer than its box. Off: the end of a long profile is cut.");

    /// <summary>Command names of romance mouse control panel.</summary>
    internal static readonly Box MouseControlText = new("Romance", "MouseControlText", "2 lines",
        "Shrinks mouse control command names that are longer than two lines. Off: a long name runs over the next row.");

    /// <summary>Command names in romance command list.</summary>
    internal static readonly Box CommandButtonText = new("Romance", "CommandButtonText", "1 line",
        "Shrinks romance command names that are longer than one line of the command button. Off: line 2 is cut.");

    /// <summary>Time left label of romance time panel.</summary>
    internal static readonly Box TimeLeftLabel = new("Romance", "TimeLeftLabel", "one line up to panel edge",
        "Widens the time left label of the romance time panel to the right, so it stays on one line. Off: a long label wraps to two lines.");

    /// <summary>Explanation text of fish book pages.</summary>
    internal static readonly Box FishExplanation = new("Fishing", "FishBookExplanation", "box height",
        "Shrinks fish explanations that are longer than their box in the fish book. Off: the end of a long explanation runs out of the box.");

    /// <summary>End follow key hint under romance points of clock window.</summary>
    internal static readonly Box EndFollowHint = new("Clock", "EndFollowHint", "box width",
        "Shrinks the end follow key hint under the romance points that is wider than its box. Off: a long hint runs out of the box.");

    /// <summary>All boxes, in setting order.</summary>
    internal static readonly Box[] All =
        [
            Choice, PostBody, Comment, TrendTitle, CardTitle.Box, IngredientsTitle, RecipeTile.Box, ProfileText, MouseControlText, CommandButtonText,
            TimeLeftLabel, FishExplanation, EndFollowHint, PictureFit.Box,
        ];

    private const string TimeLeftLabelName = "TimeGaugeText (TMP)";

    /// <remarks>Prefab minimum of profile text is 1 pt; 18 pt is the minimum of the other boxes.</remarks>
    private const float ProfileMinSize = 18f;

    /// <remarks>Prefab minimum (18 pt) is above prefab size (15 pt); 11 pt keeps two short words readable.</remarks>
    private const float MouseControlMinSize = 11f;

    /// <remarks>Same floor as the other boxes.</remarks>
    private const float FishExplanationMinSize = 18f;

    /// <remarks>Prefab minimum (18 pt) is above prefab size (17 pt); 12 pt holds about 51 characters in one line.</remarks>
    private const float CommandButtonMinSize = 12f;

    /// <remarks>Prefab minimum (18 pt) is near prefab size (22 pt), too high for English hint.</remarks>
    private const float EndFollowMinSize = 14f;

    /// <remarks>Free space between hint end and box frame, px; Japanese hint leaves about 10 px.</remarks>
    private const float EndFollowPadding = 10f;

    private const string EndFollowBoxPath = "IconWindow";

    private const string EndFollowTextPath = "RIcon/Text";

    private const string IngredientsTitleName = "UseItemTitle";

    private static readonly AccessTools.FieldRef<SNSExpandWindow, TextMeshProUGUI> _expandPostText =
        AccessTools.FieldRefAccess<SNSExpandWindow, TextMeshProUGUI>("m_postContentText");

    private static readonly AccessTools.FieldRef<SNSCommentItem, TextMeshProUGUI> _commentText =
        AccessTools.FieldRefAccess<SNSCommentItem, TextMeshProUGUI>("m_commentText");

    private static readonly AccessTools.FieldRef<SNSTrendTabManager, TextMeshProUGUI[]> _trendNames =
        AccessTools.FieldRefAccess<SNSTrendTabManager, TextMeshProUGUI[]>("m_trendNameArray");

    private static readonly AccessTools.FieldRef<CookingControl, GameObject> _recipeDetailPanel =
        AccessTools.FieldRefAccess<CookingControl, GameObject>("RecipeSyousaiPanel");

    private static readonly AccessTools.FieldRef<EditUIStatus, TextMeshProUGUI> _profileText =
        AccessTools.FieldRefAccess<EditUIStatus, TextMeshProUGUI>("m_profileText");

    private static readonly AccessTools.FieldRef<CommandSelectPanelControl, TextButton> _commandButtonPrefab =
        AccessTools.FieldRefAccess<CommandSelectPanelControl, TextButton>("buttonPrefab");

    private static readonly AccessTools.FieldRef<TextButton, TMP_Text> _buttonText =
        AccessTools.FieldRefAccess<TextButton, TMP_Text>("tmp_Text");

    private static readonly AccessTools.FieldRef<ShowRomancePoints, GameObject> _romancePointsWindow =
        AccessTools.FieldRefAccess<ShowRomancePoints, GameObject>("m_window");

    private static readonly string[] _mouseTextFields =
        ["mouseWheelControlText", "mouseMiddleClickControlText", "mouseLeftClickControlText", "mouseRightClickControlText"];

    private static TMP_Text _ingredientsTitle;

    private static bool _endFollowLogged;

    private static bool _commandButtonMissLogged;

    /// <summary>Finds TMP ingredients title under recipe detail panel.</summary>
    /// <remarks>Panel has two children with this name: uGUI text (hidden) and TMP text; only TMP one counts.</remarks>
    private static TMP_Text FindIngredientsTitle(CookingControl control)
    {
        if (_ingredientsTitle != null)
        {
            return _ingredientsTitle;
        }

        GameObject panel = _recipeDetailPanel(control);
        if (panel == null)
        {
            return null;
        }

        foreach (Transform child in panel.transform)
        {
            if (child.name == IngredientsTitleName && child.TryGetComponent(out TMP_Text text))
            {
                _ingredientsTitle = text;
                break;
            }
        }

        return _ingredientsTitle;
    }

    /// <summary>Gets visible width for end follow hint, from its left edge to box frame.</summary>
    /// <remarks>Text area reaches 203 px past box (negative right margin), so text never wraps and runs over frame.</remarks>
    private static float EndFollowWidth(TMP_Text text, RectTransform box)
    {
        Vector3 edge = box.TransformPoint(new Vector3(box.rect.xMax, 0f, 0f));
        RectTransform rect = text.rectTransform;
        return rect.InverseTransformPoint(edge).x - EndFollowPadding - (rect.rect.xMin + text.margin.x);
    }

    private static void FitEndFollowHint(ShowRomancePoints owner)
    {
        GameObject window = _romancePointsWindow(owner);
        Transform box = window != null ? window.transform.Find(EndFollowBoxPath) : null;
        Transform child = box != null ? box.Find(EndFollowTextPath) : null;
        if (child == null || !child.TryGetComponent(out TMP_Text text))
        {
            if (!_endFollowLogged)
            {
                _endFollowLogged = true;
                Plugin.Log.LogWarning($"{EndFollowHint.Feature}: {EndFollowBoxPath}/{EndFollowTextPath} not found under romance points window");
            }

            return;
        }

        var frame = (RectTransform)box;
        if (!_endFollowLogged)
        {
            _endFollowLogged = true;
            Plugin.Log.LogInfo($"{EndFollowHint.Feature}: width limit {EndFollowWidth(text, frame):0.#} px (box {frame.rect.width:0.#} px)");
        }

        EndFollowHint.Apply(text, () => LineFit.FitWidth(text, EndFollowWidth(text, frame), EndFollowMinSize), () => LineFit.Restore(text));
    }

    private static void FitFishExplanation(FishPocketBookItem item)
    {
        TMP_Text text = item.explanationText;
        if (text != null)
        {
            FishExplanation.Apply(text, () => LineFit.FitHeight(text, FishExplanationMinSize), () => LineFit.Restore(text));
        }
    }

    /// <remarks>Postfixes: translators that replace text in text setter have run when fill method returns.</remarks>
    internal static class Hooks
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ChoicesButton), nameof(ChoicesButton.SetData))]
        private static void AfterChoiceSetData(ChoicesButton __instance) => Choice.Apply(__instance.buttonText, 2);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ReceptionItemsButton), nameof(ReceptionItemsButton.TitleScroll))]
        private static void AfterTitleScroll(ReceptionItemsButton __instance) => CardTitle.Apply(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CookingControl), nameof(CookingControl.SetChoseRecipe))]
        private static void AfterSetChoseRecipe(CookingControl __instance)
        {
            TMP_Text label = FindIngredientsTitle(__instance);
            if (label != null)
            {
                IngredientsTitle.Apply(label, () => Widen.ToRight(label), () => Widen.Restore(label));
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CookingRecipeText), "Start")]
        private static void AfterRecipeTileStart(CookingRecipeText __instance) => RecipeTile.Apply(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CookingRecipeText), nameof(CookingRecipeText.ChangeNameText))]
        private static void AfterRecipeTileName(CookingRecipeText __instance) => RecipeTile.Apply(__instance);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FishPocketBook), "firstPageFish")]
        private static void AfterFishBookFirstPage(FishPocketBookItem item) => FitFishExplanation(item);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(FishPocketBook), "FishPocketBookItemUpdate")]
        private static void AfterFishBookItemUpdate(FishPocketBookItem item) => FitFishExplanation(item);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(EditUIStatus), nameof(EditUIStatus.Initialization))]
        private static void AfterEditStatus(EditUIStatus __instance)
        {
            TMP_Text text = _profileText(__instance);
            if (text != null)
            {
                ProfileText.Apply(text, () => LineFit.FitHeight(text, ProfileMinSize), () => LineFit.Restore(text));
            }
        }

        /// <remarks>
        /// Panel sets its texts from Update every frame and has no own Awake;
        /// register once per scene, then <see cref="Refit"/> follows text changes.
        /// </remarks>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(PlayController), "Awake")]
        private static void AfterPlayControllerAwake()
        {
            if (Plugin.Guard.IsOff(MouseControlText.Feature))
            {
                return;
            }

            Plugin.Guard.Run(MouseControlText.Feature, () =>
            {
                foreach (MouseControlPanelController panel in UnityEngine.Object.FindObjectsOfType<MouseControlPanelController>(true))
                {
                    foreach (string field in _mouseTextFields)
                    {
                        if (AccessTools.Field(typeof(MouseControlPanelController), field)?.GetValue(panel) is TMP_Text text)
                        {
                            MouseControlText.Apply(text, () => LineFit.Fit(text, 2, MouseControlMinSize), () => LineFit.Restore(text));
                        }
                    }
                }
            });
        }

        /// <remarks>
        /// New button is last child of prefab parent: <see cref="CommandSelectPanelControl.CreateNewButton"/> instantiates it there.
        /// Not <see cref="TextButton.ButtonText"/> setter: other panels use <see cref="TextButton"/> too.
        /// Not <see cref="CommandSelectPanelControl.LoadPlayInfo"/>: old buttons stay children until frame end (<c>Object.Destroy</c>).
        /// </remarks>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(CommandSelectPanelControl), "LoadCommandButton")]
        private static void AfterLoadCommandButton(CommandSelectPanelControl __instance)
        {
            TextButton prefab = _commandButtonPrefab(__instance);
            Transform parent = prefab != null ? prefab.transform.parent : null;
            TextButton button = null;
            if (parent != null && parent.childCount > 0)
            {
                parent.GetChild(parent.childCount - 1).TryGetComponent(out button);
            }

            TMP_Text text = button != null && button != prefab ? _buttonText(button) : null;
            if (text == null)
            {
                if (!_commandButtonMissLogged)
                {
                    _commandButtonMissLogged = true;
                    Plugin.Log.LogWarning($"{CommandButtonText.Feature}: new command button text not found as last child of button prefab parent");
                }

                return;
            }

            CommandButtonText.Apply(text, () => LineFit.Fit(text, 1, CommandButtonMinSize), () => LineFit.Restore(text));
        }

        /// <remarks>Static prefab label, no fill method; window show is the point where it becomes visible.</remarks>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShowRomancePoints), nameof(ShowRomancePoints.Show))]
        private static void AfterShowRomancePoints(ShowRomancePoints __instance, bool active)
        {
            if (active && !Plugin.Guard.IsOff(EndFollowHint.Feature))
            {
                Plugin.Guard.Run(EndFollowHint.Feature, () => FitEndFollowHint(__instance));
            }
        }

        /// <remarks>Static prefab label, no fill method; panel enable is the first point where it exists.</remarks>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ClockPanelController), "OnEnable")]
        private static void AfterClockPanelEnable(ClockPanelController __instance)
        {
            if (Plugin.Guard.IsOff(TimeLeftLabel.Feature))
            {
                return;
            }

            Plugin.Guard.Run(TimeLeftLabel.Feature, () =>
            {
                foreach (TMP_Text text in __instance.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (text.name == TimeLeftLabelName)
                    {
                        TimeLeftLabel.Apply(text, () => Widen.ToRight(text), () => Widen.Restore(text));
                    }
                }
            });
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SNSPostItem), nameof(SNSPostItem.Initialization))]
        private static void AfterPostInitialization(SNSPostItem __instance) => PostBody.Apply(__instance.PostContentText, 2);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SNSExpandWindow), nameof(SNSExpandWindow.OpenWindow))]
        private static void AfterExpandOpenWindow(SNSExpandWindow __instance) => PostBody.Apply(_expandPostText(__instance), 2);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SNSCommentItem), nameof(SNSCommentItem.Initialization))]
        private static void AfterCommentInitialization(SNSCommentItem __instance) => Comment.Apply(_commentText(__instance), 2);

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SNSTrendTabManager), nameof(SNSTrendTabManager.CreateTrend))]
        private static void AfterCreateTrend(SNSTrendTabManager __instance, int index)
        {
            TextMeshProUGUI[] names = _trendNames(__instance);
            if (names != null && index >= 0 && index < names.Length)
            {
                TrendTitle.Apply(names[index], 1);
            }
        }
    }
}
