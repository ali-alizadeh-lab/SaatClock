using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace SaatClock
{
    internal static class AppInfo
    {
        public const string Name = "SaatClock";
        public const string VersionText = "2.0.1";
        public const string Developer = "Ali Alizadeh";
        public const string GitHubUrl = "https://github.com/ali-alizadeh-lab";
        public const string GitHubLabel = "ali-alizadeh-lab";
        public const string Email = "alializaaddeh@gmail.com";
    }

    /// <summary>
    /// The complete settings user interface: sidebar, pages, live preview and footer. It edits a
    /// private working copy of the settings; nothing is persisted until Apply or OK is pressed.
    /// </summary>
    internal sealed class SettingsScene : UiScene
    {
        public const int W = 1040;
        public const int H = 680;
        public const int TitleH = 52;
        public const int SidebarW = 200;
        public const int FooterH = 68;
        public const int WindowRadius = 10;

        private const int PanelX = 216;
        private const int PanelY = 62;
        private const int PanelW = 504;
        private const int InnerX = 240;
        private const int InnerW = 456;
        private const int LabelW = 170;
        private const int CtrlX = 410;
        private const int CtrlW = 286;
        private const int RowH = 44;
        private static readonly Rectangle PreviewRect = new Rectangle(736, 104, 280, 158);

        private enum StatusKind { Hint, Saved, SaveFailed, Defaults }

        // ---- hooks used by the host window ----
        public Action ApplyClicked;
        public Action OkClicked;
        public Action CancelClicked;
        public Action MinimizeClicked;
        public Action BrowseClicked;
        public Action LanguageChanged;
        public Action<string> OpenLinkRequested;
        public Action<Color, Action<Color>> ColorRequested;
        private string effectName = string.Empty;
        private LabelWidget effectLabel;

        public readonly ClockSettings Working;
        public bool Dirty { get; private set; }

        private Func<Action, bool> uiDispatcher;
        private readonly System.Windows.Forms.Timer reconfigureTimer = new System.Windows.Forms.Timer();
        private readonly ClockRenderer previewRenderer = new ClockRenderer();
        private ClockEngine previewEngine;
        private PreviewWidget previewWidget;
        private float scale = 1f;

        private LoadedBackground previewImage;
        private string previewImagePath = string.Empty;
        private bool imageLoading;
        private int loadToken;
        private bool disposed;

        private List<Widget>[] pages;
        private int currentPage;
        private readonly List<Action> syncActions = new List<Action>();
        private readonly List<Action> stateActions = new List<Action>();
        private NavItemWidget[] navItems;
        private ButtonWidget applyButton;
        private LabelWidget statusLabel;
        private LabelWidget previewStatusLabel;
        private TextPillWidget imagePill;
        private StatusKind statusKind = StatusKind.Hint;
        private int rowY;

        public SettingsScene(ClockSettings settings)
        {
            Working = settings.Clone();
            Working.Normalize();
            LogicalSize = new Size(W, H);
            reconfigureTimer.Interval = 30;
            reconfigureTimer.Tick += delegate { reconfigureTimer.Stop(); ReconfigurePreview(); };
            Build();
            EnsureImageLoaded();
        }

        // ------------------------------------------------------------------ public API

        public int CurrentPage { get { return currentPage; } }

        /// <summary>
        /// Supplies a dispatcher backed by the owning WinForms window. This is intentionally
        /// bound after the window handle exists; SynchronizationContext.Current can be null
        /// while the scene is being constructed, before WinForms has installed its UI context.
        /// </summary>
        public void SetUiDispatcher(Func<Action, bool> dispatcher)
        {
            uiDispatcher = dispatcher;
            if (!disposed) EnsureImageLoaded();
        }

        public void SetEffectName(string name)
        {
            effectName = name ?? string.Empty;
            if (effectLabel != null)
            {
                effectLabel.Text = effectName;
                InvalidateWidget(effectLabel);
            }
        }

        public override void SetScale(float newScale)
        {
            scale = newScale;
            ReconfigurePreview();
        }

        /// <summary>Starts the live preview clock. Call once the window exists.</summary>
        public override void StartPreview()
        {
            if (previewEngine != null || disposed) return;
            previewEngine = new ClockEngine(previewRenderer, delegate(Rectangle r)
            {
                if (previewWidget != null) InvalidateWidget(previewWidget);
            });
            ReconfigurePreview();
            previewEngine.Start();
        }

        public override void SuspendPreview() { if (previewEngine != null) previewEngine.Suspend(); }
        public override void ResumePreview() { if (previewEngine != null) previewEngine.Resume(); }

        internal void SelectPageForTest(int page) { SelectPage(page); }

        public override bool IsCaptionPoint(Point windowPoint)
        {
            return windowPoint.Y < TitleH && WidgetAtWindowPoint(windowPoint) == null;
        }

        public void SetImagePath(string path)
        {
            Working.BackgroundImagePath = path ?? string.Empty;
            Working.BackgroundType = BackgroundKind.Image;
            MarkChanged();
            SyncAll();
            EnsureImageLoaded();
        }

        public void MarkSaved(bool success)
        {
            if (success) Dirty = false;
            statusKind = success ? StatusKind.Saved : StatusKind.SaveFailed;
            RefreshFooter();
        }

        // ------------------------------------------------------------------ construction

        private void Build()
        {
            ClearWidgets();
            syncActions.Clear();
            stateActions.Clear();
            Fonts.Dispose();
            Fonts = new UiFonts();

            pages = new List<Widget>[6];
            for (int i = 0; i < pages.Length; i++) pages[i] = new List<Widget>();

            // glass cards behind the pages
            Add(new PanelWidget { Bounds = new Rectangle(PanelX, PanelY, PanelW, H - FooterH - PanelY - 8) });
            Add(new PanelWidget { Bounds = new Rectangle(724, PanelY, 304, 340) });

            BuildChrome();
            BuildClockPage();
            BuildAppearancePage();
            BuildBackgroundPage();
            BuildAnimationPage();
            BuildDisplayPage();
            BuildAboutPage();

            SelectPage(currentPage);
            SyncAll();
        }

        private void BuildChrome()
        {
            Add(new CaptionButtonWidget
            {
                Kind = CaptionKind.Close,
                Bounds = new Rectangle(W - 48, 0, 48, 38),
                Clicked = delegate { if (CancelClicked != null) CancelClicked(); }
            });
            Add(new CaptionButtonWidget
            {
                Kind = CaptionKind.Minimize,
                Bounds = new Rectangle(W - 96, 0, 48, 38),
                Clicked = delegate { if (MinimizeClicked != null) MinimizeClicked(); }
            });

            string[] keys = { "nav.clock", "nav.appearance", "nav.background", "nav.animation", "nav.display", "nav.about" };
            string[] icons = { "\uE121", "\uE790", "\uEB9F", "\uE768", "\uE7F4", "\uE946" };
            navItems = new NavItemWidget[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                int page = i;
                NavItemWidget item = new NavItemWidget
                {
                    Text = Loc.T(keys[i]),
                    Icon = icons[i],
                    Bounds = new Rectangle(12, TitleH + 14 + i * 46, SidebarW - 24, 40)
                };
                item.Clicked = delegate { SelectPage(page); };
                navItems[i] = Add(item);
            }

            int bottom = H - FooterH + 16;
            applyButton = Add(new ButtonWidget
            {
                Text = Loc.T("btn.apply"),
                Bounds = new Rectangle(W - 24 - 96 * 3 - 20, bottom, 96, 36),
                Clicked = delegate { if (Dirty && ApplyClicked != null) ApplyClicked(); }
            });
            Add(new ButtonWidget
            {
                Text = Loc.T("btn.cancel"),
                Bounds = new Rectangle(W - 24 - 96 * 2 - 10, bottom, 96, 36),
                Clicked = delegate { if (CancelClicked != null) CancelClicked(); }
            });
            Add(new ButtonWidget
            {
                Text = Loc.T("btn.ok"),
                Style = ButtonStyle.Primary,
                Bounds = new Rectangle(W - 24 - 96, bottom, 96, 36),
                Clicked = delegate { if (OkClicked != null) OkClicked(); }
            });

            statusLabel = Add(new LabelWidget
            {
                Bounds = new Rectangle(InnerX, bottom - 2, 440, 40),
                Size = 12.5f,
                Color = UiPalette.TextDim
            });

            // live preview card
            Add(new LabelWidget
            {
                Text = Loc.T("preview.title"),
                Bounds = new Rectangle(740, 72, 272, 24),
                Size = 14f,
                Bold = true
            });
            previewWidget = Add(new PreviewWidget { Renderer = previewRenderer, Bounds = PreviewRect });
            previewWidget.DeviceSize = DeviceSizeOfPreview();
            previewStatusLabel = Add(new LabelWidget
            {
                Bounds = new Rectangle(740, 276, 272, 110),
                Size = 12.5f,
                Wrap = true,
                Color = UiPalette.TextDim
            });
        }

        private Size DeviceSizeOfPreview()
        {
            return new Size(Math.Max(16, (int)Math.Round(PreviewRect.Width * scale)),
                Math.Max(16, (int)Math.Round(PreviewRect.Height * scale)));
        }

        // ---- page building helpers ------------------------------------------------------

        private T OnPage<T>(int page, T widget) where T : Widget
        {
            Add(widget);
            pages[page].Add(widget);
            widget.Visible = page == currentPage;
            return widget;
        }

        private void StartPage(int page, string titleKey)
        {
            OnPage(page, new LabelWidget
            {
                Text = Loc.T(titleKey),
                Bounds = new Rectangle(InnerX, PanelY + 16, InnerW, 34),
                Size = 21f,
                Bold = true
            });
            rowY = PanelY + 68;
        }

        private void RowLabel(int page, string key)
        {
            OnPage(page, new LabelWidget
            {
                Text = Loc.T(key),
                Bounds = new Rectangle(InnerX, rowY, LabelW, 32),
                Size = 13f,
                Color = UiPalette.Text
            });
        }

        private void WideLabel(int page, string key)
        {
            OnPage(page, new LabelWidget
            {
                Text = Loc.T(key),
                Bounds = new Rectangle(InnerX, rowY, InnerW, 22),
                Size = 13f
            });
        }

        private Rectangle ControlRect()
        {
            return new Rectangle(CtrlX, rowY, CtrlW, 32);
        }

        private ToggleWidget AddToggle(int page, string key, Func<bool> get, Action<bool> set)
        {
            RowLabel(page, key);
            ToggleWidget t = OnPage(page, new ToggleWidget { Bounds = ControlRect() });
            t.Changed = delegate { set(t.Value); MarkChanged(); };
            syncActions.Add(delegate { t.SetValueSilently(get()); });
            rowY += RowH;
            return t;
        }

        private SliderWidget AddSlider(int page, string key, int min, int max, int step,
            Func<int> get, Action<int> set)
        {
            RowLabel(page, key);
            SliderWidget s = OnPage(page, new SliderWidget
            {
                Min = min, Max = max, Step = step,
                Bounds = ControlRect(),
                Format = delegate(int v) { return Loc.Percent(v); }
            });
            s.Changed = delegate { set(s.Value); MarkChanged(); };
            syncActions.Add(delegate { s.SetValueSilently(get()); });
            rowY += RowH;
            return s;
        }

        private SegmentedWidget AddSegment(int page, string key, string[] items, bool wide,
            Func<int> get, Action<int> set)
        {
            SegmentedWidget seg;
            if (wide)
            {
                WideLabel(page, key);
                rowY += 26;
                seg = OnPage(page, new SegmentedWidget { Items = items, Bounds = new Rectangle(InnerX, rowY, InnerW, 32) });
                rowY += 32 + 16;
            }
            else
            {
                RowLabel(page, key);
                seg = OnPage(page, new SegmentedWidget { Items = items, Bounds = ControlRect() });
                rowY += RowH;
            }
            SegmentedWidget captured = seg;
            seg.Changed = delegate { set(captured.Selected); MarkChanged(); };
            syncActions.Add(delegate { captured.SetSelectedSilently(get()); });
            return seg;
        }

        private SwatchWidget AddColor(int page, string key, Func<Color> get, Action<Color> set)
        {
            RowLabel(page, key);
            SwatchWidget sw = OnPage(page, new SwatchWidget { Bounds = ControlRect() });
            sw.Clicked = delegate
            {
                if (ColorRequested != null)
                    ColorRequested(get(), delegate(Color picked) { set(Color.FromArgb(255, picked)); MarkChanged(); SyncAll(); });
            };
            syncActions.Add(delegate { sw.Value = get(); InvalidateWidget(sw); });
            rowY += RowH;
            return sw;
        }

        // ---- pages ----------------------------------------------------------------------

        private void BuildClockPage()
        {
            const int P = 0;
            StartPage(P, "nav.clock");
            AddSegment(P, "clock.format", new[] { Loc.T("clock.24h"), Loc.T("clock.12h") }, false,
                () => Working.Use24Hour ? 0 : 1, v => Working.Use24Hour = v == 0);
            AddToggle(P, "clock.seconds", () => Working.ShowSeconds, v => Working.ShowSeconds = v);
            AddToggle(P, "clock.date", () => Working.ShowDate, v => Working.ShowDate = v);
            SegmentedWidget calendar = AddSegment(P, "clock.calendar", new[] { Loc.T("clock.persian"), Loc.T("clock.gregorian") }, false,
                () => Working.UsePersianDate ? 0 : 1, v => Working.UsePersianDate = v == 0);
            stateActions.Add(delegate { calendar.Enabled = Working.ShowDate; });
            AddSlider(P, "clock.size", 40, 160, 5, () => Working.ClockScale, v => Working.ClockScale = v);
            AddSlider(P, "clock.spacing", 0, 200, 10, () => Working.DigitSpacing, v => Working.DigitSpacing = v);

            RowLabel(P, "clock.position");
            PositionGridWidget grid = OnPage(P, new PositionGridWidget
            {
                Bounds = new Rectangle(CtrlX, rowY, PositionGridWidget.Cell * 3 + PositionGridWidget.Gap * 2,
                    PositionGridWidget.Cell * 3 + PositionGridWidget.Gap * 2)
            });
            grid.Changed = delegate { Working.Position = grid.Value; MarkChanged(); };
            syncActions.Add(delegate { grid.Value = Working.Position; InvalidateWidget(grid); });
        }

        private void BuildAppearancePage()
        {
            const int P = 1;
            StartPage(P, "nav.appearance");
            WideLabel(P, "app.theme");
            rowY += 28;

            const int TileW = 84, TileGap = 9, TileH = 66;
            int total = ThemePresets.All.Length + 1;
            ThemeTileWidget[] tiles = new ThemeTileWidget[total];
            for (int i = 0; i < total; i++)
            {
                int col = i % 5;
                int row = i / 5;
                bool custom = i == ThemePresets.All.Length;
                int index = custom ? ClockSettings.CustomThemeId : i;
                ThemeTileWidget tile = OnPage(P, new ThemeTileWidget
                {
                    Name = custom ? Loc.T("theme.custom") : Loc.T(ThemePresets.All[i].Key),
                    Card = custom ? Working.CardColor : ThemePresets.All[i].CardColor,
                    Digit = custom ? Working.DigitColor : ThemePresets.All[i].DigitColor,
                    Bounds = new Rectangle(InnerX + col * (TileW + TileGap), rowY + row * (TileH + 8), TileW, TileH)
                });
                tile.Clicked = delegate
                {
                    if (index == ClockSettings.CustomThemeId) return;
                    Working.Theme = index;
                    Working.DigitColor = ThemePresets.All[index].DigitColor;
                    Working.CardColor = ThemePresets.All[index].CardColor;
                    MarkChanged();
                    SyncAll();
                };
                tiles[i] = tile;
            }
            syncActions.Add(delegate
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    bool custom = i == tiles.Length - 1;
                    tiles[i].Selected = custom ? Working.Theme == ClockSettings.CustomThemeId : Working.Theme == i;
                    if (custom) { tiles[i].Card = Working.CardColor; tiles[i].Digit = Working.DigitColor; }
                    InvalidateWidget(tiles[i]);
                }
            });
            rowY += 2 * (TileH + 8) + 12;

            AddColor(P, "app.digitcolor", () => Working.DigitColor, c =>
            {
                Working.DigitColor = c;
                Working.Theme = ThemePresets.FindMatch(Working.DigitColor, Working.CardColor);
            });
            AddColor(P, "app.cardcolor", () => Working.CardColor, c =>
            {
                Working.CardColor = c;
                Working.Theme = ThemePresets.FindMatch(Working.DigitColor, Working.CardColor);
            });
            AddSlider(P, "app.radius", 0, 30, 1, () => Working.CardCornerRadius, v => Working.CardCornerRadius = v);
        }

        private void BuildBackgroundPage()
        {
            const int P = 2;
            StartPage(P, "nav.background");

            AddSegment(P, "bg.type", new[] { Loc.T("bg.default"), Loc.T("bg.color"), Loc.T("bg.image") }, true,
                () => (int)Working.BackgroundType,
                v =>
                {
                    Working.BackgroundType = (BackgroundKind)v;
                    if (Working.BackgroundType == BackgroundKind.Image) EnsureImageLoaded();
                });

            // image file row
            RowLabel(P, "bg.file");
            imagePill = OnPage(P, new TextPillWidget
            {
                Placeholder = Loc.T("bg.none"),
                Bounds = new Rectangle(CtrlX, rowY, CtrlW - 96, 32)
            });
            OnPage(P, new ButtonWidget
            {
                Text = Loc.T("btn.browse"),
                Bounds = new Rectangle(CtrlX + CtrlW - 88, rowY, 88, 32),
                Clicked = delegate { if (BrowseClicked != null) BrowseClicked(); }
            });
            syncActions.Add(delegate
            {
                imagePill.Text = string.IsNullOrEmpty(Working.BackgroundImagePath)
                    ? string.Empty : System.IO.Path.GetFileName(Working.BackgroundImagePath);
                InvalidateWidget(imagePill);
            });
            rowY += RowH;

            SegmentedWidget fit = AddSegment(P, "bg.fit", new[]
                {
                    Loc.T("bg.fill"), Loc.T("bg.fitto"), Loc.T("bg.stretch"), Loc.T("bg.center"), Loc.T("bg.tile")
                }, true,
                () => (int)Working.BackgroundFit, v => Working.BackgroundFit = (BackgroundFit)v);

            SliderWidget brightness = AddSlider(P, "bg.brightness", 10, 150, 5,
                () => Working.BackgroundBrightness, v => Working.BackgroundBrightness = v);
            ToggleWidget overlay = AddToggle(P, "bg.overlay", () => Working.OverlayEnabled, v => Working.OverlayEnabled = v);
            SliderWidget opacity = AddSlider(P, "bg.overlayopacity", 0, 90, 5,
                () => Working.OverlayOpacity, v => Working.OverlayOpacity = v);
            SwatchWidget color = AddColor(P, "bg.solidcolor", () => Working.BackgroundColor, c =>
            {
                Working.BackgroundColor = c;
                if (Working.BackgroundType == BackgroundKind.Default) Working.BackgroundType = BackgroundKind.SolidColor;
            });

            ButtonWidget reset = OnPage(P, new ButtonWidget
            {
                Text = Loc.T("btn.resetbg"),
                Bounds = new Rectangle(InnerX, rowY, 300, 34)
            });
            reset.Clicked = delegate
            {
                Working.ResetBackground();
                MarkChanged();
                SyncAll();
                EnsureImageLoaded();
            };

            stateActions.Add(delegate
            {
                bool image = Working.BackgroundType == BackgroundKind.Image;
                imagePill.Enabled = image;
                fit.Enabled = image;
                brightness.Enabled = image;
                overlay.Enabled = image;
                opacity.Enabled = image && Working.OverlayEnabled;
                color.Enabled = Working.BackgroundType != BackgroundKind.Default;
                reset.Enabled = Working.BackgroundType != BackgroundKind.Default
                    || !string.IsNullOrEmpty(Working.BackgroundImagePath)
                    || Working.BackgroundColor.ToArgb() != Color.Black.ToArgb();
            });
        }

        private void BuildAnimationPage()
        {
            const int P = 3;
            StartPage(P, "nav.animation");
            AddToggle(P, "anim.flip", () => Working.FlipEnabled, v => Working.FlipEnabled = v);
            SliderWidget speed = AddSlider(P, "anim.speed", 50, 250, 10, () => Working.AnimationSpeed, v => Working.AnimationSpeed = v);
            SegmentedWidget quality = AddSegment(P, "anim.smooth",
                new[] { Loc.T("anim.eff"), Loc.T("anim.bal"), Loc.T("anim.max") }, false,
                () => (int)Working.AnimationQuality, v => Working.AnimationQuality = (AnimationQuality)v);
            OnPage(P, new LabelWidget
            {
                Text = Loc.T("anim.hint"),
                Bounds = new Rectangle(InnerX, rowY + 6, InnerW, 64),
                Size = 12.5f,
                Wrap = true,
                Color = UiPalette.TextFaint
            });
            stateActions.Add(delegate
            {
                speed.Enabled = Working.FlipEnabled;
                quality.Enabled = Working.FlipEnabled;
            });
        }

        private void BuildDisplayPage()
        {
            const int P = 4;
            StartPage(P, "nav.display");

            AddSegment(P, "disp.mode",
                new[] { Loc.T("disp.all"), Loc.T("disp.primary"), Loc.T("disp.selected") }, false,
                () => (int)Working.MonitorMode, v => Working.MonitorMode = (MonitorMode)v);

            Screen[] screens = SafeScreens();
            string[] names = new string[screens.Length];
            for (int i = 0; i < screens.Length; i++)
                names[i] = Loc.Num(i + 1) + " · " + Loc.Num(screens[i].Bounds.Width) + "×" + Loc.Num(screens[i].Bounds.Height);
            SegmentedWidget screen = AddSegment(P, "disp.screen", names.Length > 0 ? names : new[] { "1" }, true,
                () => IndexOfSelectedScreen(screens),
                v =>
                {
                    if (v >= 0 && v < screens.Length) Working.SelectedScreen = screens[v].DeviceName;
                });

            SegmentedWidget others = AddSegment(P, "disp.others", new[] { Loc.T("disp.blank"), Loc.T("disp.leave") }, false,
                () => (int)Working.OtherMonitors, v => Working.OtherMonitors = (OtherMonitorsBehavior)v);
            AddToggle(P, "disp.cursor", () => Working.HideCursor, v => Working.HideCursor = v);
            AddSegment(P, "disp.wake", new[] { Loc.T("disp.low"), Loc.T("disp.medium"), Loc.T("disp.high") }, false,
                () => (int)Working.WakeSensitivity, v => Working.WakeSensitivity = (WakeSensitivity)v);
            AddSlider(P, "disp.brightness", 20, 100, 5, () => Working.Brightness, v => Working.Brightness = v);
            OnPage(P, new LabelWidget
            {
                Text = Loc.T("disp.hint"),
                Bounds = new Rectangle(InnerX, rowY + 2, InnerW, 40),
                Size = 12.5f,
                Wrap = true,
                Color = UiPalette.TextFaint
            });

            stateActions.Add(delegate
            {
                screen.Enabled = Working.MonitorMode == MonitorMode.SelectedMonitor;
                others.Enabled = Working.MonitorMode != MonitorMode.AllMonitors;
            });
        }

        private static Screen[] SafeScreens()
        {
            try { return Screen.AllScreens; }
            catch (Exception) { return new Screen[0]; }
        }

        private int IndexOfSelectedScreen(Screen[] screens)
        {
            for (int i = 0; i < screens.Length; i++)
                if (string.Equals(screens[i].DeviceName, Working.SelectedScreen, StringComparison.OrdinalIgnoreCase))
                    return i;
            for (int i = 0; i < screens.Length; i++)
                if (screens[i].Primary) return i;
            return 0;
        }

        private void BuildAboutPage()
        {
            const int P = 5;
            StartPage(P, "nav.about");
            OnPage(P, new LabelWidget
            {
                Text = AppInfo.Name,
                Bounds = new Rectangle(InnerX, rowY, InnerW, 34),
                Size = 26f,
                Bold = true,
                Color = UiPalette.Accent
            });
            rowY += 40;
            OnPage(P, new LabelWidget
            {
                Text = Loc.T("about.text"),
                Bounds = new Rectangle(InnerX, rowY, InnerW, 62),
                Size = 12.5f,
                Wrap = true,
                Color = UiPalette.TextDim
            });
            rowY += 76;

            RowLabel(P, "about.version");
            OnPage(P, new LabelWidget
            {
                Text = Loc.Persian ? DateFormatter.ToPersianDigits(AppInfo.VersionText) : AppInfo.VersionText,
                Bounds = ControlRect(),
                Color = UiPalette.TextDim
            });
            rowY += RowH;

            RowLabel(P, "about.effect");
            effectLabel = OnPage(P, new LabelWidget { Text = effectName, Bounds = ControlRect(), Color = UiPalette.TextDim });
            rowY += RowH;

            RowLabel(P, "about.developer");
            OnPage(P, new LabelWidget
            {
                Text = AppInfo.Developer,
                Bounds = ControlRect(),
                Color = UiPalette.TextDim
            });
            rowY += RowH;

            RowLabel(P, "about.github");
            ButtonWidget githubButton = OnPage(P, new ButtonWidget
            {
                Text = AppInfo.GitHubLabel,
                Style = ButtonStyle.Secondary,
                Bounds = ControlRect()
            });
            githubButton.Clicked = delegate
            {
                if (OpenLinkRequested != null) OpenLinkRequested(AppInfo.GitHubUrl);
            };
            rowY += RowH;

            RowLabel(P, "about.email");
            ButtonWidget emailButton = OnPage(P, new ButtonWidget
            {
                Text = AppInfo.Email,
                Style = ButtonStyle.Secondary,
                Bounds = ControlRect()
            });
            emailButton.Clicked = delegate
            {
                if (OpenLinkRequested != null) OpenLinkRequested("mailto:" + AppInfo.Email);
            };
            rowY += RowH;

            AddSegment(P, "about.language",
                new[] { Loc.T("about.lang.auto"), Loc.T("about.lang.en"), Loc.T("about.lang.fa") }, false,
                () => (int)Working.Language,
                v =>
                {
                    Working.Language = (UiLanguage)v;
                    Loc.Initialize(Working.Language);
                    Build();
                    InvalidateAll();
                    if (LanguageChanged != null) LanguageChanged();
                });

            ButtonWidget resetAll = OnPage(P, new ButtonWidget
            {
                Text = Loc.T("btn.resetall"),
                Bounds = new Rectangle(InnerX, rowY + 8, 260, 34)
            });
            resetAll.Clicked = delegate
            {
                UiLanguage keep = Working.Language;
                Working.ResetToDefaults();
                Working.Language = keep;
                statusKind = StatusKind.Defaults;
                MarkChanged();
                SyncAll();
                EnsureImageLoaded();
            };
        }

        // ------------------------------------------------------------------ state

        private void SelectPage(int page)
        {
            currentPage = page;
            for (int i = 0; i < pages.Length; i++)
                foreach (Widget w in pages[i]) w.Visible = i == page;
            for (int i = 0; i < navItems.Length; i++) navItems[i].Selected = i == page;
            InvalidateAll();
        }

        private void MarkChanged()
        {
            Working.Normalize();
            Dirty = true;
            statusKind = StatusKind.Hint;
            UpdateStates();
            RefreshFooter();
            ScheduleReconfigure();
        }

        private void SyncAll()
        {
            foreach (Action a in syncActions) a();
            UpdateStates();
            RefreshFooter();
            RefreshPreviewStatus();
            ScheduleReconfigure();
            InvalidateAll();
        }

        private void UpdateStates()
        {
            foreach (Action a in stateActions) a();
            if (applyButton != null) applyButton.Enabled = Dirty;
            InvalidateAll();
        }

        private void RefreshFooter()
        {
            if (statusLabel == null) return;
            if (Dirty && statusKind != StatusKind.Defaults)
            {
                statusLabel.Text = Loc.T("status.hint");
                statusLabel.Color = UiPalette.Warning;
            }
            else
            {
                switch (statusKind)
                {
                    case StatusKind.Saved: statusLabel.Text = Loc.T("status.saved"); statusLabel.Color = UiPalette.Accent; break;
                    case StatusKind.SaveFailed: statusLabel.Text = Loc.T("status.savefail"); statusLabel.Color = UiPalette.Danger; break;
                    case StatusKind.Defaults: statusLabel.Text = Loc.T("status.defaults"); statusLabel.Color = UiPalette.Warning; break;
                    default: statusLabel.Text = Loc.T("status.hint"); statusLabel.Color = UiPalette.TextDim; break;
                }
            }
            if (applyButton != null) applyButton.Enabled = Dirty;
            InvalidateWidget(statusLabel);
            InvalidateWidget(applyButton);
        }

        // ------------------------------------------------------------------ preview

        private void ScheduleReconfigure()
        {
            try
            {
                reconfigureTimer.Stop();
                reconfigureTimer.Start();
            }
            catch (Exception)
            {
                // No message loop available (offscreen use): rebuild right away.
                ReconfigurePreview();
            }
        }

        private void ReconfigurePreview()
        {
            if (disposed) return;
            Size device = DeviceSizeOfPreview();
            previewWidget.DeviceSize = device;
            try
            {
                LoadedBackground image = Working.BackgroundType == BackgroundKind.Image ? previewImage : null;
                previewRenderer.Configure(device, Working, image);
                if (previewEngine != null) previewEngine.Pump();
            }
            catch (Exception)
            {
                // A failed preview must never take the settings window down.
            }
            InvalidateWidget(previewWidget);
            RefreshPreviewStatus();
        }

        private void EnsureImageLoaded()
        {
            string path = Working.BackgroundImagePath;
            if (Working.BackgroundType != BackgroundKind.Image || string.IsNullOrEmpty(path))
            {
                // Invalidate any in-flight request so an old image cannot replace a newer state.
                Interlocked.Increment(ref loadToken);
                imageLoading = false;
                RefreshPreviewStatus();
                return;
            }
            if (string.Equals(path, previewImagePath, StringComparison.OrdinalIgnoreCase) && previewImage != null)
            {
                RefreshPreviewStatus();
                return;
            }

            // Do not start a worker until the owning Form has a usable UI-thread dispatcher.
            // This avoids applying GDI+/widget changes from a ThreadPool thread when the scene
            // is created before the WinForms SynchronizationContext exists.
            Func<Action, bool> dispatcher = uiDispatcher;
            if (dispatcher == null)
            {
                imageLoading = false;
                RefreshPreviewStatus();
                return;
            }

            int token = Interlocked.Increment(ref loadToken);
            imageLoading = true;
            RefreshPreviewStatus();
            ThreadPool.QueueUserWorkItem(delegate
            {
                LoadedBackground loaded = ImageLoader.Load(path, 1600);
                Action done = delegate
                {
                    if (disposed || token != loadToken) { loaded.Dispose(); return; }
                    if (previewImage != null) previewImage.Dispose();
                    previewImage = loaded;
                    previewImagePath = path;
                    imageLoading = false;
                    ReconfigurePreview();
                };

                bool posted = false;
                try { posted = dispatcher(done); }
                catch (Exception) { posted = false; }
                if (!posted) loaded.Dispose();
            });
        }

        private void RefreshPreviewStatus()
        {
            if (previewStatusLabel == null) return;
            string text = string.Empty;
            Color color = UiPalette.TextDim;

            if (Working.BackgroundType == BackgroundKind.Image)
            {
                if (string.IsNullOrEmpty(Working.BackgroundImagePath))
                {
                    text = Loc.T("bg.err.nopath");
                }
                else if (imageLoading)
                {
                    text = Loc.T("bg.loading");
                }
                else if (previewImage != null && !previewImage.IsValid)
                {
                    text = ErrorText(previewImage.Error);
                    color = UiPalette.Warning;
                }
                else if (previewImage != null)
                {
                    text = Loc.T("bg.loaded");
                }
            }
            previewStatusLabel.Text = text;
            previewStatusLabel.Color = color;
            InvalidateWidget(previewStatusLabel);
        }

        private static string ErrorText(ImageLoadError error)
        {
            switch (error)
            {
                case ImageLoadError.NotFound: return Loc.T("bg.err.notfound");
                case ImageLoadError.AccessDenied: return Loc.T("bg.err.access");
                case ImageLoadError.Unsupported: return Loc.T("bg.err.unsupported");
                case ImageLoadError.TooLarge: return Loc.T("bg.err.toolarge");
                case ImageLoadError.NoPath: return Loc.T("bg.err.nopath");
                default: return Loc.T("bg.err.failed");
            }
        }

        // ------------------------------------------------------------------ chrome painting

        protected override void DrawChrome(UiCanvas c)
        {
            Rectangle window = new Rectangle(0, 0, W, H);

            c.FillGradient(new Rectangle(0, 0, W, 240), 0, UiPalette.White(9), UiPalette.White(0));
            c.Fill(new Rectangle(0, TitleH, SidebarW, H - TitleH), 0, UiPalette.Black(64));
            c.Fill(new Rectangle(SidebarW, TitleH, 1, H - TitleH), 0, UiPalette.White(20));
            c.Fill(new Rectangle(SidebarW + 1, H - FooterH, W - SidebarW - 1, FooterH), 0, UiPalette.Black(38));
            c.Fill(new Rectangle(SidebarW + 1, H - FooterH, W - SidebarW - 1, 1), 0, UiPalette.White(20));

            // logo: a tiny flip card
            Rectangle logo = new Rectangle(20, 16, 16, 21);
            c.FillGradient(logo, 4, UiPalette.Accent, UiPalette.AccentDim);
            c.Fill(new Rectangle(logo.X, logo.Y + logo.Height / 2, logo.Width, 1), 0, UiPalette.Black(140));
            c.Text(Loc.T("app.title"), c.Fonts.Get(14f, true), UiPalette.Text, new Rectangle(46, 8, 520, 36), TextAlign.Start);

            c.Stroke(window, WindowRadius, UiPalette.White(52), 1f);
        }

        public override void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Interlocked.Increment(ref loadToken);
            uiDispatcher = null;
            reconfigureTimer.Stop();
            reconfigureTimer.Dispose();
            if (previewEngine != null) previewEngine.Dispose();
            previewRenderer.Dispose();
            if (previewImage != null) previewImage.Dispose();
            base.Dispose();
        }
    }
}
