using System;
using System.Drawing;
using System.IO;
using Forms = System.Windows.Forms;

namespace INULive
{
    // Symbol neben der Uhr; hält das Programm bedienbar, wenn das Fenster ausgeblendet ist.
    public class Tray : IDisposable
    {
        readonly Forms.NotifyIcon icon;

        public Tray(Action toggle, Action settings, Action quit)
        {
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add(Lang.T("Schreibfeld ein-/ausblenden"), null, delegate { toggle(); });
            menu.Items.Add(Lang.T("Einstellungen"), null, delegate { settings(); });
            menu.Items.Add(Lang.T("Beenden"), null, delegate { quit(); });
            icon = new Forms.NotifyIcon
            {
                Icon = Small(Forms.SystemInformation.SmallIconSize.Width), Text = "INU Live", ContextMenuStrip = menu, Visible = true
            };
            icon.MouseClick += delegate(object o, Forms.MouseEventArgs e) { if (e.Button == Forms.MouseButtons.Left) toggle(); };
        }

        // In der Größe gezeichnet, die Windows neben der Uhr braucht. Das verkleinerte Programmsymbol wäre dort nicht lesbar.
        public static Icon Small(int size)
        {
            using (var m = new MemoryStream())
            {
                Theme.WritePng(m, size);
                using (var b = new Bitmap(m)) return Icon.FromHandle(b.GetHicon());
            }
        }

        public void Tell(string text) { icon.ShowBalloonTip(6000, "INU Live", text, Forms.ToolTipIcon.Info); }
        public void Dispose() { icon.Visible = false; icon.Dispose(); }
    }
}
