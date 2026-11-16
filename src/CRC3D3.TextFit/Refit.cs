using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace CRC3D3.TextFit;

/// <summary>Fits box again when its text changes after fill, e.g. when a translator replaces it later.</summary>
/// <remarks>
/// <para>Translators may replace text after fill method returns (XUnity does so for SNS texts), so postfix fit can measure source text.</para>
/// <para><see cref="TMPro_EventManager.TEXT_CHANGED_EVENT"/> fires after each TMP mesh build, inside canvas rebuild loop,
/// where size changes are not allowed. Handler only queues box; fit runs in next <see cref="Canvas.preWillRenderCanvases"/>
/// (before canvas rebuild, so result shows in same frame),
/// subscribed only while queue has boxes. Handler cost for other texts: one table lookup per mesh build.</para>
/// <para>Text equal to last fitted text is skipped, so fit's own size change does not queue box again.</para>
/// </remarks>
internal static class Refit
{
    private static readonly ConditionalWeakTable<TMP_Text, Entry> _entries = new();
    private static List<Action> _queue = [];
    private static List<Action> _running = [];
    private static readonly Action<UnityEngine.Object> _onTextChanged = OnTextChanged;
    private static readonly Canvas.WillRenderCanvases _onWillRender = OnWillRender;
    private static bool _subscribed;
    private static bool _logged;

    /// <summary>Starts watching TMP text changes.</summary>
    internal static void Install() => TMPro_EventManager.TEXT_CHANGED_EVENT.Add(_onTextChanged);

    /// <summary>Stores fitted text of box and fit to run when text changes.</summary>
    /// <param name="text">Fitted text.</param>
    /// <param name="fit">Fit of box, same as at fill.</param>
    internal static void Track(TMP_Text text, Action fit)
    {
        Entry entry = _entries.GetValue(text, t => new Entry(t));
        entry.Fitted = text.text;
        entry.Fit = fit;
    }

    /// <summary>Runs fit at next <see cref="Canvas.preWillRenderCanvases"/>, outside canvas rebuild loop.</summary>
    /// <remarks>For callbacks that can fire inside rebuild loop, where rect and font size changes are not allowed.</remarks>
    internal static void Queue(Action fit)
    {
        _queue.Add(fit);
        if (!_subscribed)
        {
            _subscribed = true;
            Canvas.preWillRenderCanvases += _onWillRender;
        }
    }

    private static void OnTextChanged(UnityEngine.Object obj)
    {
        if (obj is not TMP_Text text || !_entries.TryGetValue(text, out Entry entry) || entry.Queued
            || string.Equals(entry.Fitted, text.text, StringComparison.Ordinal))
        {
            return;
        }

        entry.Queued = true;
        Queue(entry.Run);
    }

    /// <remarks>Items queued during a pass run at next render: lists swap before pass, so a fit that queues itself cannot loop.</remarks>
    private static void OnWillRender()
    {
        Canvas.preWillRenderCanvases -= _onWillRender;
        _subscribed = false;
        (_queue, _running) = (_running, _queue);
        try
        {
            for (int i = 0; i < _running.Count; i++)
            {
                _running[i]();
            }
        }
        finally
        {
            _running.Clear();
        }
    }

    private sealed class Entry
    {
        public Entry(TMP_Text text)
        {
            Text = text;
            Run = () =>
            {
                Queued = false;
                if (Text == null)
                {
                    return;
                }

                if (!_logged)
                {
                    _logged = true;
                    Plugin.Log.LogInfo($"Text changed after fill, first fit again: {Text.name}");
                }

                Fit();
            };
        }

        public TMP_Text Text { get; }

        public string Fitted { get; set; }

        public Action Fit { get; set; }

        public bool Queued { get; set; }

        /// <summary>Queued work, made once so text events allocate nothing.</summary>
        public Action Run { get; }
    }
}
