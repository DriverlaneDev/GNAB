using Gnab.Capture;
using Gnab.Editing;
using Gnab.Hotkeys;
using Gnab.Imaging;
using Gnab.Settings;
using Gnab.UI;

namespace Gnab;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly HotkeyManager _hotkeyManager = new();
    private AppSettings _settings;
    private bool _captureInProgress;

    public TrayApplicationContext()
    {
        _settings = SettingsManager.Load(SettingsManager.DefaultPath);
        ThemeManager.Refresh(_settings.Theme);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Capture Full Screen", null, (_, _) => Capture(CaptureMode.FullScreen));
        menu.Items.Add("Capture Region", null, (_, _) => Capture(CaptureMode.Region));
        menu.Items.Add("Capture Active Window", null, (_, _) => Capture(CaptureMode.ActiveWindow));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Settings...", null, (_, _) => OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitApp());

        _trayIcon = new NotifyIcon
        {
            Icon = IconFactory.CreateTrayIcon(),
            Text = $"GNAB v{AppInfo.Version}",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => Capture(CaptureMode.Region);

        RegisterHotkeys();
    }

    private void RegisterHotkeys()
    {
        // Hotkeys now stay registered for the whole time Settings is open (see OpenSettings), so this
        // can run against combos that are already live — e.g. right after ShowDialog closes. Always
        // starting from a clean slate avoids re-registering an already-registered combo, which Windows
        // rejects as a conflict and would wrongly report as "unavailable".
        _hotkeyManager.UnregisterAll();

        var failed = new List<string>();
        TryRegister("Full screen", _settings.FullScreenHotkey, CaptureMode.FullScreen, failed);
        TryRegister("Region", _settings.RegionHotkey, CaptureMode.Region, failed);
        TryRegister("Active window", _settings.ActiveWindowHotkey, CaptureMode.ActiveWindow, failed);

        if (failed.Count > 0)
        {
            Alert("Hotkey unavailable",
                $"Already in use by another app, so it won't work in GNAB: {string.Join(", ", failed)}. " +
                "Pick a different combination in Settings > Hotkeys.");
        }
    }

    private void TryRegister(string label, HotkeyCombo combo, CaptureMode mode, List<string> failed)
    {
        if (combo.IsAssigned && !_hotkeyManager.Register((int)mode, combo, () => Capture(mode)))
        {
            failed.Add($"{label} ({combo})");
        }
    }

    private void Capture(CaptureMode mode)
    {
        // A capture already in flight means a modal dialog (region select, the ask prompt, or
        // markup) is open — without this guard, a second hotkey/tray trigger re-enters here,
        // captures that dialog itself, and stacks another one on top of it.
        if (_captureInProgress) return;
        _captureInProgress = true;
        try
        {
            ThemeManager.Refresh(_settings.Theme);

            // Loop so "Retry" on the prompt can re-run the same capture mode — e.g. redo a region drag
            // — without the user pressing the hotkey again. Each pass grabs a fresh capture.
            bool retry;
            do
            {
                using var bmp = mode switch
                {
                    CaptureMode.FullScreen => ScreenCapture.CaptureFullScreen(),
                    CaptureMode.ActiveWindow => ScreenCapture.CaptureActiveWindow(),
                    CaptureMode.Region => CaptureRegionInteractive(),
                    _ => null
                };

                if (bmp == null) return;
                retry = ProcessCapture(bmp);
            }
            while (retry);
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex);
            Alert("Screenshot failed", @"Something went wrong with that capture. Details: %AppData%\Gnab\error.log", ToolTipIcon.Error);
        }
        finally
        {
            _captureInProgress = false;
        }
    }

    private Bitmap? CaptureRegionInteractive()
    {
        using var full = ScreenCapture.CaptureFullScreen();
        using var selector = new RegionSelectForm((Bitmap)full.Clone());
        selector.ShowDialog();
        return selector.Result;
    }

    /// <returns>True if the user chose Retry and the caller should re-capture; false when done.</returns>
    private bool ProcessCapture(Bitmap bmp)
    {
        var action = ResolveAction();
        switch (action)
        {
            case CaptureAction.Retry:
                return true;
            case CaptureAction.Cancel:
                break;
            case CaptureAction.Markup:
                ProcessMarkup(bmp);
                break;
            case CaptureAction.CopyText:
                ProcessCopyText(bmp);
                break;
            default:
                Deliver(bmp, action);
                break;
        }

        return false;
    }

    /// <summary>Saves, copies and/or opens the editor for a finished image, then reports how it went.</summary>
    private void Deliver(Bitmap bmp, CaptureAction action)
    {
        // On a failed save keep going: Save + Copy can still deliver the clipboard half.
        string? savedPath = null;
        var saveFailed = action is CaptureAction.Save or CaptureAction.SaveAndCopy && !TrySaveCapture(bmp, out savedPath);

        var shouldCopy = action is CaptureAction.Copy or CaptureAction.SaveAndCopy or CaptureAction.Edit;
        var copied = shouldCopy && ClipboardHelper.TrySetImage(bmp);

        if (action == CaptureAction.Edit)
        {
            var launch = EditorLauncher.OpenBlank(_settings);
            if (launch != EditorLaunchResult.Launched)
            {
                // The user asked for an editor and none appeared, so silence would read as "it's broken".
                var clipboardNote = copied ? "Copied to the clipboard" : "Could not copy to the clipboard";
                var reason = launch == EditorLaunchResult.NotConfigured
                    ? "no editor is set. Choose one in Settings > Editor."
                    : "the editor couldn't be opened. Check it in Settings > Editor.";
                Alert("No editor opened", $"{clipboardNote}, but {reason}");
                return;
            }
        }

        if (saveFailed)
        {
            var where = _settings.SaveMode == SaveMode.AutoSave ? $" to {_settings.AutoSaveFolder}" : "";
            var clipboardNote = copied ? " It was copied to the clipboard." : "";
            Alert("Screenshot not saved",
                $@"Couldn't save{where}.{clipboardNote} Details: %AppData%\Gnab\error.log", ToolTipIcon.Error);
            return;
        }

        var message = savedPath
            ?? (shouldCopy ? (copied ? "Copied to clipboard" : "Could not copy to clipboard") : "No changes made");
        Notify("Screenshot captured", message, shouldCopy && !copied ? ToolTipIcon.Warning : ToolTipIcon.Info);
    }

    /// <summary>Routine confirmation, which the user can turn off in Settings.</summary>
    private void Notify(string title, string message, ToolTipIcon icon = ToolTipIcon.Info)
    {
        if (_settings.ShowNotifications) Alert(title, message, icon);
    }

    /// <summary>Always shown, even with per-capture notifications off: something didn't go as asked.</summary>
    private void Alert(string title, string message, ToolTipIcon icon = ToolTipIcon.Warning) =>
        _trayIcon.ShowBalloonTip(5000, title, message, icon); // Windows ignores the timeout since Vista.

    private CaptureAction ResolveAction()
    {
        switch (_settings.DefaultAction)
        {
            case DefaultAction.Save: return CaptureAction.Save;
            case DefaultAction.Copy: return CaptureAction.Copy;
            case DefaultAction.SaveAndCopy: return CaptureAction.SaveAndCopy;
            case DefaultAction.Edit: return CaptureAction.Edit;
            case DefaultAction.Markup: return CaptureAction.Markup;
            default:
                using (var prompt = new CapturePromptForm())
                {
                    prompt.ShowDialog();
                    return prompt.ChosenAction;
                }
        }
    }

    // The no-result cases here always alert: the user explicitly asked for text.
    private void ProcessCopyText(Bitmap bmp)
    {
        string? text;
        try
        {
            // RecognizeAsync runs off the UI thread, so blocking here can't deadlock on a sync context.
            text = Task.Run(() => OcrService.RecognizeAsync(bmp)).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            // OCR is best-effort; a failure must never take down the capture pipeline.
            ErrorLog.Write(ex);
            Alert("Text capture failed", "Couldn't read text from that screenshot.");
            return;
        }

        if (text == null)
        {
            Alert("Text capture unavailable",
                "No OCR language is installed. Add one under Windows Settings > Time & language > Language & region.");
        }
        else if (string.IsNullOrWhiteSpace(text))
        {
            Alert("No text found", "GNAB didn't find any readable text in that screenshot.");
        }
        else if (!ClipboardHelper.TrySetText(text))
        {
            Alert("Clipboard busy", "Found text, but couldn't copy it — try again.");
        }
        else
        {
            var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
            Notify("Text copied", words == 1 ? "Copied 1 word to the clipboard" : $"Copied {words} words to the clipboard");
        }
    }

    private void ProcessMarkup(Bitmap bmp)
    {
        using var markupForm = new MarkupForm(bmp);
        markupForm.ShowDialog();

        using var edited = markupForm.EditedImage;
        if (edited == null)
        {
            Notify("Screenshot captured", "Markup discarded");
            return;
        }

        Deliver(edited, markupForm.Outcome == MarkupForm.MarkupOutcome.Save ? CaptureAction.Save : CaptureAction.Copy);
    }

    /// <returns>False if saving failed. True with a null path means the user cancelled the dialog.</returns>
    private bool TrySaveCapture(Bitmap bmp, out string? savedPath)
    {
        try
        {
            savedPath = SaveCapture(bmp);
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex);
            savedPath = null;
            return false;
        }
    }

    private string? SaveCapture(Bitmap bmp)
    {
        var name = $"Screenshot_{DateTime.Now:yyyyMMdd_HHmmss}";
        if (_settings.SaveMode == SaveMode.AutoSave)
        {
            Directory.CreateDirectory(_settings.AutoSaveFolder);
            return ImageSaver.SaveUnique(bmp, _settings.AutoSaveFolder, name, _settings.Format, _settings.JpegQuality);
        }

        using var sfd = new SaveFileDialog
        {
            FileName = $"{name}.{ImageSaver.Extension(_settings.Format)}",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Filter = ImageSaver.SaveDialogFilter(_settings.Format),
            // Otherwise the dialog leaves GNAB running from whatever folder was picked.
            RestoreDirectory = true
        };
        if (sfd.ShowDialog() != DialogResult.OK) return null;

        ImageSaver.Save(bmp, sfd.FileName, _settings.Format, _settings.JpegQuality);
        return sfd.FileName;
    }

    private void OpenSettings()
    {
        ThemeManager.Refresh(_settings.Theme);

        using var form = new SettingsForm(_settings);
        // Hotkeys stay live while Settings is open so capture still works — they're only paused for
        // the brief moment a HotkeyField is actively recording a new combination, so that pressing
        // e.g. Ctrl+Shift+F to record doesn't also trigger a live capture.
        form.HotkeyCapturingChanged += capturing =>
        {
            if (capturing) _hotkeyManager.UnregisterAll();
            else RegisterHotkeys();
        };

        if (form.ShowDialog() == DialogResult.OK)
        {
            _settings = form.Result;
            ThemeManager.Refresh(_settings.Theme);
            try
            {
                SettingsManager.Save(_settings, SettingsManager.DefaultPath);
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                Alert("Settings not saved",
                    @"Your changes work until GNAB closes. Details: %AppData%\Gnab\error.log", ToolTipIcon.Error);
            }
        }

        RegisterHotkeys();
    }

    private void ExitApp()
    {
        _hotkeyManager.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
