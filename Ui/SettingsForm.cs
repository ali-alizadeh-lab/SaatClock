using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace SaatClock
{
    /// <summary>
    /// The screensaver settings dialog (/c). A thin host: the glass window, the scene with all
    /// pages, and the native dialogs (file picker, colour picker) that the scene asks for.
    /// </summary>
    internal sealed class SettingsForm : GlassWindow
    {
        private readonly SettingsScene sceneRef;

        public SettingsForm(ClockSettings current)
            : base(CreateScene(current), current.GlassPreference)
        {
            sceneRef = (SettingsScene)Scene;
            Text = Loc.T("app.title");

            sceneRef.ApplyClicked = delegate { Save(); };
            sceneRef.OkClicked = delegate { OkAndClose(); };
            sceneRef.CancelClicked = delegate { CancelAndClose(); };
            sceneRef.MinimizeClicked = delegate { WindowState = FormWindowState.Minimized; };
            sceneRef.BrowseClicked = BrowseForImage;
            sceneRef.ColorRequested = PickColor;
            sceneRef.OpenLinkRequested = OpenExternalLink;
            sceneRef.LanguageChanged = delegate { Text = Loc.T("app.title"); };

            // Some WinForms hosts can create a form handle during base construction. In that
            // case OnHandleCreated ran before sceneRef was assigned, so bind once more here.
            if (IsHandleCreated) BindSceneDispatcher();
        }

        private static SettingsScene CreateScene(ClockSettings current)
        {
            Loc.Initialize(current.Language);
            return new SettingsScene(current);
        }

        protected override void OnGlassReady()
        {
            if (sceneRef != null)
                sceneRef.SetEffectName(Loc.T(Backdrop.DisplayNameKey));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            BindSceneDispatcher();
        }

        private void BindSceneDispatcher()
        {
            if (sceneRef == null || IsDisposed || Disposing || !IsHandleCreated) return;

            // The scene is created before the Form handle. Bind image-load callbacks only once
            // BeginInvoke has a real WinForms handle to target.
            sceneRef.SetUiDispatcher(delegate(Action callback)
            {
                if (callback == null || IsDisposed || Disposing || !IsHandleCreated) return false;
                try
                {
                    BeginInvoke(callback);
                    return true;
                }
                catch (Exception)
                {
                    // The form may be closing or its handle may be recreated. The worker will
                    // dispose the decoded image when posting is rejected.
                    return false;
                }
            });
        }

        protected override void OnEscapePressed() { CancelAndClose(); }

        protected override void OnEnterPressed() { OkAndClose(); }

        private bool Save()
        {
            try
            {
                SettingsStore.Save(sceneRef.Working);
                sceneRef.MarkSaved(true);
                return true;
            }
            catch (Exception)
            {
                sceneRef.MarkSaved(false);
                return false;
            }
        }

        private void OkAndClose()
        {
            if (sceneRef.Dirty && !Save()) return;     // stay open when saving failed
            DialogResult = DialogResult.OK;
            Close();
        }

        private void CancelAndClose()
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void OpenExternalLink(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
                MessageBox.Show(this, Loc.T("about.link.error"), Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BrowseForImage()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = Loc.T("bg.file");
                dialog.Filter = ImageLoader.DialogFilter;
                dialog.CheckFileExists = true;
                dialog.CheckPathExists = true;
                dialog.Multiselect = false;
                dialog.RestoreDirectory = true;

                string current = sceneRef.Working.BackgroundImagePath;
                try
                {
                    if (!string.IsNullOrEmpty(current) && Directory.Exists(Path.GetDirectoryName(current)))
                        dialog.InitialDirectory = Path.GetDirectoryName(current);
                    else
                        dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                }
                catch (ArgumentException) { }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                    sceneRef.SetImagePath(dialog.FileName);
            }
        }

        private void PickColor(Color current, Action<Color> apply)
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                dialog.Color = Color.FromArgb(255, current);
                dialog.FullOpen = true;
                dialog.AnyColor = true;
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    apply(dialog.Color);
            }
        }
    }
}
