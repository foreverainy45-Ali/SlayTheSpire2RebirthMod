using Godot;
using HarmonyLib;
using JmcModLib.Prefabs;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace SeedRestart;

internal sealed class RestartUi
{
    private readonly Node _owner;
    private CanvasLayer? _layer;
    private CanvasLayer? _loadingLayer;
    private Label? _text;
    private NGenericPopup? _loadingPopup;
    private NVerticalPopup? _loadingPanel;
    private MegaRichTextLabel? _quoteLabel;
    private Callable? _nativeCancelCallable;
    private string _nativeKey = "";
    private string _key = "";
    internal bool NativeLoadingOpen
    {
        get
        {
            try
            {
                return GodotObject.IsInstanceValid(_loadingLayer) && _loadingLayer!.IsInsideTree() &&
                    GodotObject.IsInstanceValid(_loadingPopup) && _loadingPopup!.IsInsideTree();
            }
            catch (ObjectDisposedException) { return false; }
        }
    }
    internal string? LoadingStatus { get; private set; }
    internal string? LoadingQuote { get; private set; }
    internal bool NativeVoteOpen => NativeLoadingOpen && _nativeKey.StartsWith("vote-", StringComparison.Ordinal);
    internal string? RenderedQuote => GodotObject.IsInstanceValid(_quoteLabel) ? _quoteLabel!.Text : null;
    internal bool QuoteBottomCentered => GodotObject.IsInstanceValid(_quoteLabel) &&
        _quoteLabel!.HorizontalAlignment == HorizontalAlignment.Center &&
        _quoteLabel.VerticalAlignment == VerticalAlignment.Center &&
        _quoteLabel.AnchorTop >= 0.7f && _quoteLabel.AnchorBottom <= 0.91f;

    // Reuse the game's popup scene and fonts; the mod ships no PCK or copied game assets.
    public RestartUi(Node owner) => _owner = owner;
    public void ShowPreview(string? quote)
    {
        Close();
        string status = ModText.T("正在加载新局资源…（仅预览）");
        string close = ModText.T("关闭预览");
        try
        {
            CreatePersistentVotePopup("preview", status, close, Close);
            _quoteLabel = CreateQuoteLabel(_loadingPanel!, quote);
        }
        catch (Exception e)
        {
            Log.Warn("[Rebirth] Native preview unavailable: " + e.Message);
            CloseNativePopup();
            ShowOverlay("preview-fallback", status + "\n\n" + quote, (close, Close));
        }
    }

    // Jmc returns a completed false task when it cannot create the native popup.
    // A later false result means the player closed it or the scene was removed.
    public static async Task MessageAsync(string title, string body)
    {
        string heading = ModText.T(title), text = ModText.T(body), ok = ModText.T("知道了");
        try
        {
            if (NModalContainer.Instance?.OpenModal != null) return;
#if RUNTIME_PROBE
            RuntimeProbe.Fault("notice");
#endif
            var popup = JmcConfirmationPopup.ShowMessageAsync(heading, text, ok, true, typeof(RestartUi).Assembly);
            if (!popup.IsCompletedSuccessfully || popup.Result)
            {
                await popup;
                return;
            }
            Log.Warn("[Rebirth] Native notice could not be created.");
        }
        catch (Exception e)
        {
            Log.Warn("[Rebirth] Native notice unavailable: " + e.Message);
        }
        if (NGame.Instance is not { } game || !GodotObject.IsInstanceValid(game) || !game.IsInsideTree()) return;
        var view = ModEntry.Controller?.View ?? new RestartUi(game);
        view.ShowOverlay("notice-fallback:" + heading + text, heading + "\n\n" + text, (ok, view.CloseOverlay));
    }

    public void ShowLoading(string status, string? quote)
    {
        LoadingStatus = status;
        LoadingQuote = quote;
        string fallbackBody = string.IsNullOrWhiteSpace(quote)
            ? status
            : $"{status}\n\n{quote}";
        try
        {
            if (_nativeKey == "loading" && NativeLoadingOpen && GodotObject.IsInstanceValid(_loadingPanel))
            {
                _loadingPanel!.SetText(ModText.T("Rebirth · 快速重开"), status);
                if (GodotObject.IsInstanceValid(_quoteLabel)) _quoteLabel!.Text = quote ?? "";
                CloseOverlay();
                return;
            }
        }
        catch (ObjectDisposedException)
        {
            // Scene teardown can dispose the native view before its handle observes closure.
        }
        catch (Exception e)
        {
            Log.Warn("[SeedRestart] Native loading popup could not be updated; reopening or using fallback: " + e.Message);
        }
        CloseNativePopup();
        try
        {
            CreatePersistentLoadingPopup(status, quote);
        }
        catch (Exception e)
        {
            Log.Warn("[SeedRestart] Native loading popup unavailable during scene transition; using fallback: " + e.Message);
            CloseNativePopup();
        }
        if (NativeLoadingOpen)
        {
            CloseOverlay();
            return;
        }
        ShowOverlay("loading-fallback", fallbackBody);
    }

    public void ShowVoteWaiting(string key, string text, string cancelLabel, Action cancelAction)
    {
        LoadingStatus = null;
        LoadingQuote = null;
        try
        {
            if (_nativeKey == key && NativeLoadingOpen && GodotObject.IsInstanceValid(_loadingPanel))
            {
                _loadingPanel!.SetText(ModText.T("Rebirth · 快速重开"), text);
                CloseOverlay();
                return;
            }
        }
        catch (Exception e)
        {
            Log.Warn("[SeedRestart] Native vote popup could not be updated; reopening or using fallback: " + e.Message);
        }
        CloseNativePopup();
        try
        {
            CreatePersistentVotePopup(key, text, cancelLabel, cancelAction);
        }
        catch (Exception e)
        {
            Log.Warn("[SeedRestart] Native vote popup unavailable; using fallback: " + e.Message);
            CloseNativePopup();
        }
        if (NativeLoadingOpen)
        {
            CloseOverlay();
            return;
        }
        ShowOverlay(key + "-fallback", text, (cancelLabel, cancelAction));
    }

    private void ShowOverlay(string key, string text, params (string Label, Action Action)[] actions)
    {
        if (_key == key && GodotObject.IsInstanceValid(_layer)) { _text!.Text = text; return; }
        CloseOverlay();
        _key = key;
        _layer = new CanvasLayer { Name = "SeedRestartOverlay", Layer = 110 };
        var backdrop = new ColorRect { Color = new Color(0, 0, 0, 0.8f), MouseFilter = Control.MouseFilterEnum.Stop };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(640, 240) };
        var margin = new MarginContainer();
        foreach (var side in new[] { "margin_left", "margin_right", "margin_top", "margin_bottom" }) margin.AddThemeConstantOverride(side, 28);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 22);
        _text = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(590, 120) };
        _text.AddThemeFontSizeOverride("font_size", 25);
        column.AddChild(_text);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        row.AddThemeConstantOverride("separation", 24);
        foreach (var action in actions)
        {
            var button = new Button { Text = action.Label, CustomMinimumSize = new Vector2(145, 50) };
            button.AddThemeFontSizeOverride("font_size", 22);
            button.Pressed += () => action.Action();
            row.AddChild(button);
        }
        column.AddChild(row);
        margin.AddChild(column);
        panel.AddChild(margin);
        center.AddChild(panel);
        backdrop.AddChild(center);
        _layer.AddChild(backdrop);
        _owner.AddChild(_layer);
        if (row.GetChildCount() > 0) ((Button)row.GetChild(0)).GrabFocus();
    }

    public void Close()
    {
        CloseLoadingPopup();
        CloseOverlay();
    }

    private void CloseLoadingPopup()
    {
        CloseNativePopup();
        LoadingStatus = null;
        LoadingQuote = null;
    }

    private static void HideWaitingButtons(NVerticalPopup panel)
    {
        panel.YesButton.Visible = false;
        panel.NoButton.Visible = false;
        panel.YesButton.FocusMode = Control.FocusModeEnum.None;
        panel.NoButton.FocusMode = Control.FocusModeEnum.None;
        panel.YesButton.MouseFilter = Control.MouseFilterEnum.Ignore;
        panel.NoButton.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    private void CreatePersistentLoadingPopup(string status, string? quote)
    {
        // A scene-owned NModalContainer is destroyed while the run changes rooms. Keeping the
        // native popup under NGame lets the same stone panel remain visible through that gap.
        _loadingLayer = new CanvasLayer { Name = "SeedRestartLoading", Layer = 120 };
        var backdrop = new ColorRect
        {
            Name = "Backstop",
            Color = new Color(0, 0, 0, 0.8f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _loadingPopup = NGenericPopup.Create() ?? throw new InvalidOperationException("游戏原生提示框创建失败");
        _loadingPopup.Name = "NativeStonePopup";
        _loadingLayer.AddChild(backdrop);
        _loadingLayer.AddChild(_loadingPopup);
        _owner.AddChild(_loadingLayer);
        _loadingPanel = _loadingPopup.GetNode<NVerticalPopup>("VerticalPopup");
        _nativeKey = "loading";
        _loadingPanel.SetText(ModText.T("Rebirth · 快速重开"), status);
        HideWaitingButtons(_loadingPanel);
        _quoteLabel = CreateQuoteLabel(_loadingPanel, quote);
    }

    private void CreatePersistentVotePopup(string key, string text, string cancelLabel, Action cancelAction)
    {
        _loadingLayer = new CanvasLayer { Name = "SeedRestartVoteWaiting", Layer = 120 };
        var backdrop = new ColorRect
        {
            Name = "Backstop",
            Color = new Color(0, 0, 0, 0.8f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _loadingPopup = NGenericPopup.Create() ?? throw new InvalidOperationException("游戏原生提示框创建失败");
        _loadingPopup.Name = "NativeStoneVotePopup";
        _loadingLayer.AddChild(backdrop);
        _loadingLayer.AddChild(_loadingPopup);
        _owner.AddChild(_loadingLayer);
        _loadingPanel = _loadingPopup.GetNode<NVerticalPopup>("VerticalPopup");
        _nativeKey = key;
        _loadingPanel.SetText(ModText.T("Rebirth · 快速重开"), text);
        _loadingPanel.YesButton.Visible = false;
        _loadingPanel.YesButton.FocusMode = Control.FocusModeEnum.None;
        _loadingPanel.YesButton.MouseFilter = Control.MouseFilterEnum.Ignore;
        _loadingPanel.NoButton.Visible = true;
        _loadingPanel.NoButton.IsYes = false;
        _loadingPanel.NoButton.SetText(cancelLabel);
        _loadingPanel.NoButton.FocusMode = Control.FocusModeEnum.All;
        _loadingPanel.NoButton.MouseFilter = Control.MouseFilterEnum.Stop;
        _nativeCancelCallable = Callable.From<NButton>(_ => cancelAction());
        _loadingPanel.NoButton.Connect(NClickableControl.SignalName.Released, _nativeCancelCallable.Value);
        _loadingPanel.NoButton.GrabFocus();
    }

    private static MegaRichTextLabel CreateQuoteLabel(NVerticalPopup panel, string? quote)
    {
        var bodyLabel = (MegaRichTextLabel?)AccessTools.Property(typeof(NVerticalPopup), "BodyLabel").GetValue(panel)
            ?? throw new InvalidOperationException("游戏原生提示框正文节点不可用");
        var label = (MegaRichTextLabel)bodyLabel.Duplicate();
        label.Name = "SeedRestartQuote";
        label.Text = quote ?? "";
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.AutoSizeEnabled = true;
        label.MinFontSize = 18;
        label.MaxFontSize = 26;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        label.AnchorLeft = 0.12f;
        label.AnchorRight = 0.88f;
        label.AnchorTop = 0.72f;
        label.AnchorBottom = 0.9f;
        label.OffsetLeft = label.OffsetTop = label.OffsetRight = label.OffsetBottom = 0;
        panel.AddChild(label);
        return label;
    }

    private void CloseNativePopup()
    {
        try
        {
            if (GodotObject.IsInstanceValid(_loadingLayer))
            {
                _loadingLayer!.GetParent()?.RemoveChild(_loadingLayer);
                _loadingLayer.QueueFree();
            }
            else if (GodotObject.IsInstanceValid(_loadingPopup) && _loadingPopup!.IsInsideTree())
            {
                _loadingPopup.QueueFree();
            }
        }
        catch (Exception e) when (e is ObjectDisposedException or InvalidOperationException)
        {
            Log.Debug("[SeedRestart] Native loading popup was already released: " + e.Message);
        }
        ClearNativeReferences();
    }

    private void ClearNativeReferences()
    {
        _loadingLayer = null;
        _loadingPopup = null;
        _loadingPanel = null;
        _quoteLabel = null;
        _nativeCancelCallable = null;
        _nativeKey = "";
    }

    private void CloseOverlay()
    {
        if (GodotObject.IsInstanceValid(_layer))
        {
            _layer!.GetParent()?.RemoveChild(_layer);
            _layer.QueueFree();
        }
        _layer = null;
        _text = null;
        _key = "";
    }

}
