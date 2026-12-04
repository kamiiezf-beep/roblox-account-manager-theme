// Drop this file into "RBX Alt Manager\Classes\" in the real project.
//
// The app already keeps its palette in static fields on the ThemeEditor form.
// Rather than fight that system, this pushes the new palette into it and then
// asks every open form to re-apply. Net effect: one call repaints the whole app
// in the redesign's colours, and the existing ThemeEditor dialog keeps working.
//
// The custom controls in Theme.cs (ThemedButton, ThemedSwitch, Card, ...) read
// Palette directly and ignore these statics, so both paths agree.

using System.Drawing;
using System.Windows.Forms;
using Ollie.Theme;

namespace RBX_Alt_Manager
{
    public static class ThemeBridge
    {
        /// <summary>
        /// Writes the redesign palette into the app's existing theme statics.
        /// Call once at startup, after ThemeEditor.LoadTheme() so a user's saved
        /// theme is what wins if they have one.
        /// </summary>
        public static void InstallPalette()
        {
            ThemeEditor.AccountBackground = Palette.Background;
            ThemeEditor.AccountForeground = Palette.Text;

            ThemeEditor.ButtonsBackground = Palette.Raised;
            ThemeEditor.ButtonsForeground = Palette.Text;
            ThemeEditor.ButtonsBorder = Palette.Line;
            ThemeEditor.ButtonStyle = FlatStyle.Flat;

            ThemeEditor.FormsBackground = Palette.Background;
            ThemeEditor.FormsForeground = Palette.Text;

            ThemeEditor.TextBoxesBackground = Palette.Raised;
            ThemeEditor.TextBoxesForeground = Palette.Text;
            ThemeEditor.TextBoxesBorder = Palette.Line;

            ThemeEditor.LabelBackground = Palette.Background;
            ThemeEditor.LabelForeground = Palette.Text;
            ThemeEditor.LabelTransparent = true;

            ThemeEditor.UseDarkTopBar = true;
            ThemeEditor.ShowHeaders = true;
            ThemeEditor.LightImages = false;
        }

        /// <summary>
        /// Re-applies the palette to every form that is still open. Tolerates
        /// forms that are closed or disposed, which is the normal case at startup.
        /// </summary>
        public static void RepaintAll()
        {
            foreach (Form form in Application.OpenForms)
            {
                switch (form)
                {
                    case AccountManager manager:
                        manager.ApplyTheme();
                        break;
                    case AccountUtils utils:
                        utils.ApplyTheme();
                        break;
                    case ServerList servers:
                        servers.ApplyTheme();
                        break;
                    default:
                        ThemeApplier.Apply(form);
                        break;
                }
            }
        }
    }
}
