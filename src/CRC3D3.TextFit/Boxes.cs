using AdvSystem;
using CRC.UI;
using CRC.UI.SNS;
using HarmonyLib;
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

    /// <summary>All boxes, in setting order.</summary>
    internal static readonly Box[] All = [Choice, PostBody, Comment, TrendTitle, CardTitle.Box, IngredientsTitle, PictureFit.Box];

    private const string IngredientsTitleName = "UseItemTitle";

    private static readonly AccessTools.FieldRef<SNSExpandWindow, TextMeshProUGUI> _expandPostText =
        AccessTools.FieldRefAccess<SNSExpandWindow, TextMeshProUGUI>("m_postContentText");

    private static readonly AccessTools.FieldRef<SNSCommentItem, TextMeshProUGUI> _commentText =
        AccessTools.FieldRefAccess<SNSCommentItem, TextMeshProUGUI>("m_commentText");

    private static readonly AccessTools.FieldRef<SNSTrendTabManager, TextMeshProUGUI[]> _trendNames =
        AccessTools.FieldRefAccess<SNSTrendTabManager, TextMeshProUGUI[]>("m_trendNameArray");

    private static readonly AccessTools.FieldRef<CookingControl, GameObject> _recipeDetailPanel =
        AccessTools.FieldRefAccess<CookingControl, GameObject>("RecipeSyousaiPanel");

    private static TMP_Text _ingredientsTitle;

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
