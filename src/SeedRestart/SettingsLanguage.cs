using System.Reflection;
using Godot;
using HarmonyLib;
using JmcModLib.Config.Entry;
using JmcModLib.Config.UI;
using JmcModLib.Utils;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;

namespace SeedRestart;

internal static class ModText
{
    internal static bool English => RestartSettings.Language == "en";
    internal static string T(string text) => RestartSettings.Language switch
    {
        "en" => EnglishText.Translate(text),
        _ => text
    };

    internal static string LanguageName(string code) => code switch
    {
        "zh-CN" => "简体中文",
        "en" => "English",
        _ => code
    };
}

internal static class SettingsLanguage
{
    private static readonly Type? Panel = typeof(L10n).Assembly.GetType("JmcModLib.Config.UI.ModSettingsPanel");

    // Jmc normally follows the game locale. Only override this assembly's fallback
    // labels; the original groups and keys also identify persisted settings.
    internal static void Install(Harmony harmony)
    {
        try
        {
            harmony.Patch(AccessTools.Method(typeof(L10n), nameof(L10n.ResolveAny)),
                postfix: new HarmonyMethod(typeof(SettingsLanguage), nameof(Localize)));
            var editor = Panel?.GetMethod("BuildDropdownEditor", BindingFlags.NonPublic | BindingFlags.Instance);
            if (editor != null)
                harmony.Patch(editor, prefix: new HarmonyMethod(typeof(SettingsLanguage), nameof(BuildLanguageList)));
        }
        catch (Exception e)
        {
            Log.Warn("[SeedRestart] Jmc settings translation unavailable: " + e.Message);
        }
    }

    private static void Localize(Assembly? assembly, string? fallback, ref string __result)
    {
        if (assembly == RestartSettings.Assembly && !string.IsNullOrEmpty(fallback))
            __result = ModText.T(fallback);
    }

    // Jmc 1.10.2's cloned dropdown items lack their label on beta 0.115.0.
    // Use a regular Godot selector only for Rebirth's language field.
    private static bool BuildLanguageList(ConfigEntry entry, UIDropdownAttribute? dropdownAttribute,
        List<Control> focusableControls, ref Control __result)
    {
        if (entry.Assembly != RestartSettings.Assembly || entry.StorageKey != RestartSettings.LanguageKey ||
            dropdownAttribute == null) return true;
        var options = dropdownAttribute.Options;
        var selector = new OptionButton
        {
            Name = "RebirthLanguage", FocusMode = Control.FocusModeEnum.All,
            CustomMinimumSize = new Vector2(260, 50)
        };
        var font = new SystemFont { FontNames = ["Microsoft YaHei UI", "Noto Sans CJK SC", "Arial"] };
        selector.AddThemeFontOverride("font", font);
        selector.AddThemeFontSizeOverride("font_size", 25);
        selector.GetPopup().AddThemeFontOverride("font", font);
        selector.GetPopup().AddThemeFontSizeOverride("font_size", 25);
        for (int i = 0; i < options.Count; i++)
        {
            selector.AddItem(ModText.LanguageName(options[i]));
            if (options[i] == RestartSettings.Language) selector.Select(i);
        }
        selector.ItemSelected += index =>
        {
            if (index >= 0 && index < options.Count) entry.SetValue(options[(int)index]);
        };
        focusableControls.Add(selector);
        __result = selector;
        return false;
    }

    // Defer until the dropdown has finished processing its click. Older Jmc
    // versions can still rebuild the labels when the user reopens settings.
    internal static void RefreshPanel()
    {
        Callable.From(() =>
        {
            try
            {
                var game = NGame.Instance;
                var type = Panel;
                if (game == null || type == null) return;
                var refresh = type.GetMethod("OnLocaleChanged", BindingFlags.Instance | BindingFlags.NonPublic);
                if (refresh == null) return;
                foreach (var node in game.FindChildren("*", "", true, false))
                    if (type.IsInstanceOfType(node) && node is Control { Visible: true })
                        refresh.Invoke(node, null);
            }
            catch (Exception e)
            {
                Log.Warn("[SeedRestart] Reopen settings to refresh translations: " + e.Message);
            }
        }).CallDeferred();
    }
}
