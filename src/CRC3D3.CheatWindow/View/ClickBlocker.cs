using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CRC3D3.CheatWindow.View;

/// <summary>Transparent uGUI cover under cheat window that takes clicks meant for it.</summary>
/// <remarks>
/// <para>IMGUI window does not stop uGUI raycasts, so without cover, click on window also hits CRC3D3 button under it.
/// Own overlay canvas, sort order 32000, above every CRC3D3 canvas (highest order set in code: 300).
/// Event system sorts overlay raycasters by sort order.</para>
/// <para>CRC3D3 <see cref="EventSystemCameraControlBlocker"/> stops camera control while any raycast hits UI, so cover also stops camera drag over window.
/// Canvas without scaler: one canvas unit = one screen px, as IMGUI without GUI matrix.</para>
/// </remarks>
internal static class ClickBlocker
{
    private const int SortOrder = 32000;

    private static GameObject _root;
    private static RectTransform _cover;
    private static Rect _covered;
    private static int _coveredScreenHeight;

    /// <summary>Shows or hides cover; first show builds it.</summary>
    public static void SetActive(bool active)
    {
        if (!active)
        {
            if (_root != null) _root.SetActive(false);
            return;
        }

        if (_root == null) Build();

        _root.SetActive(true);
    }

    /// <summary>Moves cover to window rectangle; no change when rectangle and screen height are same as last time.</summary>
    /// <param name="window">Cheat window rectangle in IMGUI coordinates (px, y from top).</param>
    public static void Cover(Rect window)
    {
        if (_cover == null || (window == _covered && Screen.height == _coveredScreenHeight)) return;

        _covered = window;
        _coveredScreenHeight = Screen.height;
        _cover.anchoredPosition = new Vector2(window.x, Screen.height - window.yMax);
        _cover.sizeDelta = window.size;
    }

    private static void Build()
    {
        _root = new GameObject("CRC3D3 CheatWindow ClickBlocker XUAIGNORE");
        Object.DontDestroyOnLoad(_root);
        Canvas canvas = _root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortOrder;
        _root.AddComponent<GraphicRaycaster>();

        _cover = AddCover("Cover XUAIGNORE");
        _covered = default;
        Plugin.Log.LogInfo($"Click blocker built: overlay order {SortOrder}");
    }

    private static RectTransform AddCover(string name)
    {
        var cover = new GameObject(name, typeof(RectTransform));
        cover.transform.SetParent(_root.transform, false);
        var rect = (RectTransform)cover.transform;
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
        Image image = cover.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;

        // Graphic raycaster skips graphic with depth -1; culled transparent mesh probably gets depth -1 (Unity source not checked).
        image.canvasRenderer.cullTransparentMesh = false;
        return rect;
    }
}
