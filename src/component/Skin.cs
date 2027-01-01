// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using LiveSplit.Model;
using Microsoft.Win32;

namespace OoT26
{
    // Gives LiveSplit itself the look of the settings page: windows, menus and the background of the timer. Nothing is
    // stored, and everything gets its own look back when it is switched off or the component is gone.
    // Only grey and white controls are changed: a control with a colour shows a setting of the layout
    internal sealed class Skin : IMessageFilter, IDisposable
    {
        private const int Paint = 0x000F;
        private static Skin working;     // two at once would take the look of each other for the one of LiveSplit
        private readonly LiveSplitState state;
        private readonly Dictionary<Form, FormSkin> forms = new Dictionary<Form, FormSkin>();
        private Look look;
        private TimerSkin timer;
        private ToolStripRenderer menusBefore;
        private Control page;
        private bool whole, on;
        private int nextCare;
        private Exception error;         // from a moment when nobody could catch it: reported by the next Follow

        public Skin(LiveSplitState state)
        {
            this.state = state;
        }

        // Called all the time. "all": every window and menu, otherwise only the window that shows the page
        public void Follow(bool all, bool timerToo, Control settingsPage)
        {
            if (error != null) throw error;
            page = settingsPage;
            if (all != whole) Off();
            whole = all;
            bool shown = page != null && !page.IsDisposed && page.Visible;
            if (!whole && !timerToo && !shown)
            {
                if (on) Off();
                return;
            }
            if (!on)
            {
                if (working != null) working.Off();   // of a layout that is being replaced
                working = this;
                on = true;
                DarkBars(true);
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) look = new Look(g.DpiX / 96f);
                if (whole)
                {
                    menusBefore = ToolStripManager.Renderer;
                    ToolStripManager.Renderer = new MenuSkin(look);
                    Application.AddMessageFilter(this);
                }
            }
            if (!timerToo && timer != null)
            {
                timer.Dispose();
                timer = null;
            }
            if (timerToo && timer == null && state.Form != null && state.Form.IsHandleCreated) timer = TimerSkin.On(state, look);
            foreach (Form form in Open())
                if (Mine(form)) Dress(form);
            foreach (Form form in new List<Form>(forms.Keys))
                if (!form.Visible) Undress(form);
            if (Environment.TickCount - nextCare < 0) return;
            nextCare = Environment.TickCount + 100;
            foreach (FormSkin form in new List<FormSkin>(forms.Values)) form.Care();
        }

        private static List<Form> Open()
        {
            var open = new List<Form>();
            try { foreach (Form form in Application.OpenForms) open.Add(form); }
            catch (InvalidOperationException) { }   // another thread opened or closed a window: the rest comes next time
            return open;
        }

        private bool Mine(Form form)
        {
            return form != state.Form && form.Visible && !form.InvokeRequired && form.IsHandleCreated && !form.IsDisposed && (whole || page != null && page.Visible && page.FindForm() == form);
        }

        private void Dress(Form form)
        {
            if (forms.ContainsKey(form)) return;
            forms[form] = new FormSkin(form, look, whole ? null : page);
            form.Disposed += Gone;
        }

        private void Gone(object sender, EventArgs e)
        {
            Undress((Form)sender);
        }

        // Also when the window is only closed: the pages of other components live on and are shown in a new window next time
        private void Undress(Form form)
        {
            FormSkin skin;
            if (!forms.TryGetValue(form, out skin)) return;
            forms.Remove(form);
            form.Disposed -= Gone;
            skin.Dispose();
        }

        // Before a new window is painted for the first time: otherwise it would show its own look for a moment.
        // An error here would end LiveSplit
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != Paint || error != null) return false;
            try
            {
                Control control = Control.FromChildHandle(m.HWnd);
                Form form = control == null ? null : control.FindForm();
                if (form != null && !forms.ContainsKey(form) && Mine(form)) Dress(form);
            }
            catch (Exception e) { error = e; }
            return false;
        }

        public void Off()
        {
            if (!on) return;
            on = false;
            if (working == this) working = null;
            Application.RemoveMessageFilter(this);
            if (menusBefore != null) ToolStripManager.Renderer = menusBefore;
            menusBefore = null;
            if (timer != null) timer.Dispose();
            timer = null;
            foreach (Form form in new List<Form>(forms.Keys)) Undress(form);
            DarkBars(false);
            look.Dispose();
        }

        // Windows gives a program dark scroll bars only if it asks for them. Before Windows 10 1809 it cannot
        private static void DarkBars(bool dark)
        {
            int build;
            if (!int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", "0")), out build) || build < 17763) return;
            try { SetPreferredAppMode(dark ? 2 : 0); }
            catch (EntryPointNotFoundException) { }
        }

        [DllImport("uxtheme.dll", EntryPoint = "#135")]
        private static extern int SetPreferredAppMode(int mode);

        public void Dispose()
        {
            Off();
        }
    }

    // The background of the timer window. The wood is painted first, and LiveSplit asks its layout for the background every time it
    // paints: only for that moment the layout names none, so nothing of it can get into the layout file
    internal sealed class TimerSkin : IDisposable
    {
        private readonly LiveSplitState state;
        private readonly Form form;
        private readonly Look look;
        private readonly PaintEventHandler paint;
        private Bitmap picture;

        // null = another LiveSplit version that paints in another way
        public static TimerSkin On(LiveSplitState state, Look look)
        {
            MethodInfo own = null;
            for (Type type = state.Form.GetType(); type != null && own == null; type = type.BaseType)
                own = type.GetMethod("TimerForm_Paint", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            var paint = own == null ? null : (PaintEventHandler)Delegate.CreateDelegate(typeof(PaintEventHandler), state.Form, own, false);
            return new TimerSkin(state, look, paint);
        }

        private TimerSkin(LiveSplitState state, Look look, PaintEventHandler paint)
        {
            this.state = state;
            this.look = look;
            this.paint = paint;
            form = state.Form;
            if (paint == null) return;
            form.Paint -= paint;
            form.Paint += PaintTimer;
            form.Invalidate();
        }

        private void PaintTimer(object sender, PaintEventArgs e)
        {
            LiveSplit.Options.LayoutSettings settings = state.Layout == null ? null : state.Layout.Settings;
            if (settings == null || Keeps(settings))
            {
                paint(sender, e);
                return;
            }
            GraphicsState before = e.Graphics.Save();
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.DrawImageUnscaled(Picture(), 0, 0);
            e.Graphics.Restore(before);
            // LiveSplit paints no background of one colour that is transparent
            LiveSplit.Options.BackgroundType type = settings.BackgroundType;
            Color first = settings.BackgroundColor, second = settings.BackgroundColor2;
            try
            {
                settings.BackgroundType = LiveSplit.Options.BackgroundType.SolidColor;
                settings.BackgroundColor = settings.BackgroundColor2 = Color.Transparent;
                paint(sender, e);
            }
            finally
            {
                settings.BackgroundType = type;
                settings.BackgroundColor = first;
                settings.BackgroundColor2 = second;
            }
        }

        // An own picture or video stays, and what a stream makes transparent: a strong colour, or the switch for it that some
        // LiveSplit versions have
        private static bool Keeps(LiveSplit.Options.LayoutSettings settings)
        {
            if ((int)settings.BackgroundType >= (int)LiveSplit.Options.BackgroundType.Image) return true;
            Color colour = settings.BackgroundColor;
            if (colour.A > 0 && Math.Max(colour.R, Math.Max(colour.G, colour.B)) - Math.Min(colour.R, Math.Min(colour.G, colour.B)) > 60) return true;
            PropertyInfo clear = settings.GetType().GetProperty("TransparentBackgroundForCapture");
            return clear != null && true.Equals(clear.GetValue(settings, null));
        }

        // Boards with a brass rim, as large as the window
        private Bitmap Picture()
        {
            if (picture != null && picture.Size == form.Size) return picture;
            if (picture != null) picture.Dispose();
            picture = new Bitmap(Math.Max(1, form.Width), Math.Max(1, form.Height), System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(picture))
            {
                var all = new Rectangle(Point.Empty, picture.Size);
                using (var boards = new TextureBrush(Look.Wood)) g.FillRectangle(boards, all);
                using (var shade = new SolidBrush(Color.FromArgb(120, 8, 4, 2))) g.FillRectangle(shade, all);
                look.Rim(g, all);
            }
            return picture;
        }

        public void Dispose()
        {
            if (paint == null) return;
            if (!form.IsDisposed)
            {
                form.Paint -= PaintTimer;
                form.Paint += paint;
                form.Invalidate();
            }
            if (picture != null) picture.Dispose();
        }
    }

    // One window with everything in it
    internal sealed class FormSkin : IDisposable
    {
        private readonly Form form;
        private readonly Look look;
        private readonly Control only;   // the page: then everything in its tab stays as it is
        private readonly HashSet<Control> known = new HashSet<Control>();
        private readonly List<Action> undo = new List<Action>(), care = new List<Action>();
        private readonly List<Binding> shown = new List<Binding>();   // colours of the layout that a control shows
        private Exception error;         // of a control that was added later, reported by the next Care

        public FormSkin(Form form, Look look, Control only)
        {
            this.form = form;
            this.look = look;
            this.only = only;
            form.SuspendLayout();
            Remember(form);
            try { Quietly(() => Dress(form)); }
            catch (Exception)
            {
                Undo();   // never half of the look
                throw;
            }
            finally { form.ResumeLayout(); }
            Caption(true);
            form.Invalidate(true);
        }

        // LiveSplit colours some windows again later
        public void Care()
        {
            if (error != null) throw error;
            if (!form.IsDisposed) Quietly(() => { foreach (Action action in care.ToArray()) action(); });
        }

        private void Remember(Control control)
        {
            foreach (Binding binding in control.DataBindings)
                if (binding.PropertyName == "BackColor" || binding.PropertyName == "ForeColor") shown.Add(binding);
            foreach (Control child in Children(control)) Remember(child);
        }

        // A field whose colour was never set shows the colour of the window around it. When that one changes, LiveSplit would
        // take it for a choice of the user and save it in the layout
        private void Quietly(Action change)
        {
            var unset = new List<Binding>();
            foreach (Binding binding in shown)
            {
                if (binding.Control == null || binding.DataSourceUpdateMode != DataSourceUpdateMode.OnPropertyChanged
                    || TypeDescriptor.GetProperties(binding.Control)[binding.PropertyName].ShouldSerializeValue(binding.Control)) continue;
                binding.DataSourceUpdateMode = DataSourceUpdateMode.Never;
                unset.Add(binding);
            }
            try { change(); }
            finally
            {
                foreach (Binding binding in unset)
                {
                    try { binding.ReadValue(); }   // else it is saved when the field loses the focus
                    catch (Exception) { }
                    binding.DataSourceUpdateMode = DataSourceUpdateMode.OnPropertyChanged;
                }
            }
        }

        // Also what is disposed: LiveSplit disposes the pages of other components with the window and shows them again.
        // One control that fails must not keep the others in this look
        private void Undo()
        {
            Quietly(() =>
            {
                for (int i = undo.Count - 1; i >= 0; i--)
                    try { undo[i](); }
                    catch (Exception) { }
            });
            shown.Clear();
            undo.Clear();
            care.Clear();
        }

        public void Dispose()
        {
            Undo();
            if (form.IsDisposed || !form.IsHandleCreated) return;
            Caption(false);
            form.Invalidate(true);
        }

        private void Dress(Control control)
        {
            if (control is SettingsPage || !known.Add(control)) return;
            ControlEventHandler added = (sender, e) =>
            {
                if (error != null) return;
                try
                {
                    Remember(e.Control);
                    Quietly(() => Dress(e.Control));
                }
                catch (Exception x) { error = x; }   // it would hit whoever adds the control
                e.Control.Invalidate(true);
            };
            control.ControlAdded += added;
            undo.Add(() => control.ControlAdded -= added);

            var tab = control as TabControl;
            var button = control as Button;
            if (control is Form) Boards(control);
            else if (tab != null)
            {
                var painter = new TabPainter(tab, look);
                undo.Add(painter.Off);
                // Room for the gold rim around the names, and above the frame below them
                Point padding = tab.Padding;
                tab.Padding = new Point(look.P(14), look.P(7));
                undo.Add(() => tab.Padding = padding);
            }
            else if (control is TabPage)
            {
                // Only the page lies in it, and LiveSplit shows the other tabs in their own look
                if (only != null) return;
                Boards(control);
            }
            else if (button != null) Dress(button);
            else if (control is TextBoxBase || control is ListControl || control is UpDownBase || control is ListView || control is TreeView) DressInput(control);
            else if (control is DataGridView) Dress((DataGridView)control);
            else if (control is CheckBox || control is RadioButton) DressTick((ButtonBase)control);
            else if (control is TrackBar || control is ToolStrip) Colours(control, Look.Tone, Look.Cream);
            else if (control is PictureBox) { }
            else
            {
                var link = control as LinkLabel;
                if (link != null)
                {
                    Color before = link.LinkColor;
                    link.LinkColor = Look.Gold;
                    undo.Add(() => link.LinkColor = before);
                }
                Colours(control, Color.Transparent, Look.Cream);
                if (control is GroupBox) DressGroup(control);
            }
            if (control is ScrollableControl) DarkBars(control);
            if (control.ContextMenuStrip != null) Dress(control.ContextMenuStrip);
            if (control is UpDownBase)
            {
                DressArrows(control.Controls[0]);
                return;   // its parts are not for others
            }
            foreach (Control child in new List<Control>(Children(control))) Dress(child);
        }

        private static IEnumerable<Control> Children(Control control)
        {
            foreach (Control child in control.Controls) yield return child;
        }

        private static bool Grey(Color colour)
        {
            return colour.IsSystemColor || colour.A < 255 || Math.Abs(colour.R - colour.G) < 4 && Math.Abs(colour.G - colour.B) < 4;
        }

        private void Colours(Control control, Color back, Color front)
        {
            Colour(control, "BackColor", back, () => control.BackColor, value => control.BackColor = value);
            Colour(control, "ForeColor", front, () => control.ForeColor, value => control.ForeColor = value);
        }

        private void Colour(Control control, string name, Color wanted, Func<Color> read, Action<Color> write)
        {
            // Bound to a setting: a change here would change the setting
            if (control.DataBindings[name] != null) return;
            PropertyDescriptor property = TypeDescriptor.GetProperties(control)[name];
            Color before = Color.Empty, made = wanted;
            bool changed = false;   // a colour that was the same before is not taken away again
            bool shows = control is Label && name == "BackColor";   // white can be a colour that is shown, in the colour picker
            Action put = () =>
            {
                // Without a colour of its own a control shows the one of its window
                bool own = property.ShouldSerializeValue(control);
                Color now = read();
                if (own && (now == made || !Grey(now) || shows && now.A == 255 && !now.IsSystemColor)) return;
                before = own ? now : Color.Empty;
                changed = true;
                try { write(made); }
                catch (ArgumentException) { write(made = Look.Night); }   // no transparent background possible
            };
            put();
            care.Add(put);
            undo.Add(() => { if (changed && read() == made) write(before); });
        }

        private void Boards(Control control)
        {
            var page = control as TabPage;
            bool style = page != null && page.UseVisualStyleBackColor;
            if (style) undo.Add(() => page.UseVisualStyleBackColor = true);
            Colours(control, Look.Night, Look.Cream);
            Image before = control.BackgroundImage;
            ImageLayout layout = control.BackgroundImageLayout;
            control.BackgroundImageLayout = ImageLayout.Tile;
            control.BackgroundImage = Look.Wood;
            undo.Add(() => { control.BackgroundImage = before; control.BackgroundImageLayout = layout; });
        }

        private void DressInput(Control control)
        {
            Colours(control, Look.Input, Look.Cream);
            var box = control as ComboBox;
            if (box != null)
            {
                var painter = new ListPainter(box, look);
                FlatStyle before = box.FlatStyle;
                // Otherwise Windows fades between its own colours
                Action flat = () => { if (box.FlatStyle != FlatStyle.Flat) box.FlatStyle = FlatStyle.Flat; };
                flat();
                care.Add(flat);
                undo.Add(() => { painter.Off(); box.FlatStyle = before; });
            }
            var text = control as TextBoxBase;
            if (text != null && text.BorderStyle == BorderStyle.Fixed3D)
            {
                text.BorderStyle = BorderStyle.FixedSingle;
                undo.Add(() => text.BorderStyle = BorderStyle.Fixed3D);
            }
            DarkBars(control);
        }

        private void Dress(DataGridView grid)
        {
            Color back = grid.BackgroundColor, lines = grid.GridColor;
            DataGridViewCellStyle cells = grid.DefaultCellStyle, heads = grid.ColumnHeadersDefaultCellStyle, rows = grid.RowHeadersDefaultCellStyle;
            bool styles = grid.EnableHeadersVisualStyles;
            Action put = () =>
            {
                if (grid.BackgroundColor == Look.Night) return;
                grid.EnableHeadersVisualStyles = false;
                grid.BackgroundColor = Look.Night;
                grid.GridColor = Color.FromArgb(86, 58, 30);
                grid.DefaultCellStyle = new DataGridViewCellStyle(cells) { BackColor = Look.Input, ForeColor = Look.Cream, SelectionBackColor = Color.FromArgb(120, 78, 36), SelectionForeColor = Look.Cream };
                grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle(heads) { BackColor = Color.FromArgb(62, 36, 18), ForeColor = Look.Gold };
                grid.RowHeadersDefaultCellStyle = new DataGridViewCellStyle(rows) { BackColor = Color.FromArgb(62, 36, 18), ForeColor = Look.Gold };
            };
            put();
            care.Add(put);
            DarkBars(grid);
            undo.Add(() =>
            {
                grid.EnableHeadersVisualStyles = styles;
                grid.BackgroundColor = back;
                grid.GridColor = lines;
                grid.DefaultCellStyle = cells;
                grid.ColumnHeadersDefaultCellStyle = heads;
                grid.RowHeadersDefaultCellStyle = rows;
            });
        }

        // Painted over; a button that shows a colour stays
        private void Dress(Button button)
        {
            if (button.DataBindings["BackColor"] != null || button.FlatStyle == FlatStyle.Popup) return;
            if (TypeDescriptor.GetProperties(button)["BackColor"].ShouldSerializeValue(button) && !Grey(button.BackColor)) return;
            bool over = false;
            PaintEventHandler paint = (sender, e) =>
            {
                Graphics g = e.Graphics;
                Rectangle all = button.ClientRectangle;
                Behind(g, button);
                look.Plate(g, Part.Small, all);
                if (button.Enabled && (over || button.Focused)) look.Plate(g, Part.SmallGlow, all);
                Image image = button.Image ?? button.BackgroundImage;
                if (image != null)
                {
                    float zoom = Math.Min(1, Math.Min((all.Width - 12f) / image.Width, (all.Height - 12f) / image.Height));
                    Look.Best(g);
                    g.DrawImage(image, all.Width / 2f - image.Width * zoom / 2, all.Height / 2f - image.Height * zoom / 2, image.Width * zoom, image.Height * zoom);
                }
                Look.Write(g, button.UseMnemonic ? button.Text.Replace("&", "") : button.Text, button.Font, all, button.Enabled ? Look.Cream : Look.Pale,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
            EventHandler enter = (sender, e) => { over = true; button.Invalidate(); }, leave = (sender, e) => { over = false; button.Invalidate(); };
            button.Paint += paint;
            button.MouseEnter += enter;
            button.MouseLeave += leave;
            undo.Add(() => { button.Paint -= paint; button.MouseEnter -= enter; button.MouseLeave -= leave; });
        }

        // What lies below a control: the boards of the window or tab, exactly where they are
        public static void Behind(Graphics g, Control control)
        {
            Control below = control.Parent;
            var at = control.Location;
            while (below != null && below.BackgroundImage != Look.Wood && below.Parent != null)
            {
                at.Offset(below.Location);
                below = below.Parent;
            }
            using (var boards = new TextureBrush(Look.Wood))
            {
                boards.TranslateTransform(-at.X, -at.Y);
                g.FillRectangle(boards, control.ClientRectangle);
            }
        }

        // The two small buttons of a box for numbers
        private void DressArrows(Control arrows)
        {
            PaintEventHandler paint = (sender, e) =>
            {
                int x = arrows.Width / 2, half = look.P(3), quarter = arrows.Height / 4;
                e.Graphics.Clear(Look.Input);
                using (var gold = new SolidBrush(arrows.Enabled ? Look.Gold : Look.Pale))
                {
                    e.Graphics.FillPolygon(gold, new[] { new Point(x - half, quarter + half / 2), new Point(x + half, quarter + half / 2), new Point(x, quarter - half / 2 - 1) });
                    e.Graphics.FillPolygon(gold, new[] { new Point(x - half, quarter * 3 - half / 2), new Point(x + half, quarter * 3 - half / 2), new Point(x, quarter * 3 + half / 2 + 1) });
                }
            };
            arrows.Paint += paint;
            undo.Add(() => arrows.Paint -= paint);
        }

        private void DressGroup(Control group)
        {
            PaintEventHandler paint = (sender, e) =>
            {
                Behind(e.Graphics, group);
                Size words = TextRenderer.MeasureText(e.Graphics, group.Text, group.Font);
                int top = words.Height / 2;
                using (var edge = new Pen(Look.Brass))
                {
                    e.Graphics.DrawLines(edge, new[] { new Point(6, top), new Point(0, top), new Point(0, group.Height - 1), new Point(group.Width - 1, group.Height - 1), new Point(group.Width - 1, top), new Point(8 + words.Width, top) });
                }
                Look.Write(e.Graphics, group.Text, group.Font, new Rectangle(9, 0, group.Width - 9, words.Height), Look.Gold, TextFormatFlags.SingleLine);
            };
            group.Paint += paint;
            undo.Add(() => group.Paint -= paint);
        }

        private void DressTick(ButtonBase box)
        {
            // The new colour switches this off. The property says "no" already because of the new colour of the window
            PropertyDescriptor style = TypeDescriptor.GetProperties(box)["UseVisualStyleBackColor"];
            bool own = style.ShouldSerializeValue(box), was = box.UseVisualStyleBackColor;
            undo.Add(() => { if (own) box.UseVisualStyleBackColor = was; else style.ResetValue(box); });
            Colours(box, Color.Transparent, Look.Cream);
            PaintEventHandler paint = (sender, e) =>
            {
                var tick = box as CheckBox;
                var radio = box as RadioButton;
                ContentAlignment where = tick != null ? tick.CheckAlign : radio.CheckAlign;
                if (where != ContentAlignment.MiddleLeft && where != ContentAlignment.TopLeft && where != ContentAlignment.MiddleRight) return;
                int size = look.P(15);
                int x = where == ContentAlignment.MiddleRight ? box.Width - size : -1, y = where == ContentAlignment.TopLeft ? 0 : (box.Height - size + 1) / 2;
                look.Draw(e.Graphics, (tick != null ? tick.Checked : radio.Checked) ? Part.TickOn : Part.TickOff, new Rectangle(x, y, size, size));
            };
            box.Paint += paint;
            undo.Add(() => box.Paint -= paint);
        }

        // Menus of single controls. LiveSplit gives some of them a painter of their own
        private void Dress(ToolStrip menu)
        {
            ToolStripRenderer painter = null;
            ToolStripRenderMode mode = menu.RenderMode;
            Action put = () =>
            {
                if (menu.RenderMode == ToolStripRenderMode.ManagerRenderMode) return;
                mode = menu.RenderMode;
                painter = mode == ToolStripRenderMode.Custom ? menu.Renderer : null;
                menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
            };
            put();
            care.Add(put);
            undo.Add(() =>
            {
                if (painter == null) menu.RenderMode = mode;
                else
                {
                    menu.Renderer = null;   // the menu still knows its painter and would ignore the same one
                    menu.Renderer = painter;
                }
            });
        }

        // Dark scroll bars, since Windows 10. A control can get a new window later
        private void DarkBars(Control control)
        {
            EventHandler put = (sender, e) => SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
            if (control.IsHandleCreated) put(null, null);
            control.HandleCreated += put;
            undo.Add(() =>
            {
                control.HandleCreated -= put;
                if (control.IsHandleCreated) SetWindowTheme(control.Handle, null, null);
            });
        }

        // Dark title bar: Windows 11 takes the colour, Windows 10 at least the dark style, older ones ignore both
        private void Caption(bool dark)
        {
            try
            {
                int style = dark ? 1 : 0, colour = dark ? ColorTranslator.ToWin32(Look.Night) : -1;   // -1 = the normal colour
                DwmSetWindowAttribute(form.Handle, 20, ref style, 4);
                DwmSetWindowAttribute(form.Handle, 35, ref colour, 4);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr window, string name, string part);
    }

    // Some controls are always painted by Windows in its own colours: takes over the painting
    internal abstract class Painter : NativeWindow
    {
        private const int PaintMessage = 0x000F, EraseBackground = 0x0014;
        protected readonly Look look;
        private readonly Control control;

        protected Painter(Control control, Look look)
        {
            this.control = control;
            this.look = look;
            control.HandleCreated += Attach;   // some settings of a control make a new window for it
            if (control.IsHandleCreated) AssignHandle(control.Handle);
        }

        private void Attach(object sender, EventArgs e)
        {
            ReleaseHandle();
            AssignHandle(control.Handle);
        }

        public void Off()
        {
            control.HandleCreated -= Attach;
            ReleaseHandle();
        }

        protected abstract void Paint(Graphics g);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == EraseBackground)
            {
                m.Result = (IntPtr)1;
                return;
            }
            if (m.Msg != PaintMessage)
            {
                base.WndProc(ref m);
                return;
            }
            PaintArea area;
            IntPtr target = BeginPaint(Handle, out area);
            try
            {
                using (Graphics window = Graphics.FromHdc(target))
                using (BufferedGraphics buffer = BufferedGraphicsManager.Current.Allocate(window, control.ClientRectangle))
                {
                    Paint(buffer.Graphics);
                    // The box for typing in a list is a window of its own and paints itself
                    IntPtr box = FindWindowEx(Handle, IntPtr.Zero, "Edit", null);
                    WindowArea at;
                    if (box != IntPtr.Zero && GetWindowRect(box, out at))
                        window.ExcludeClip(control.RectangleToClient(Rectangle.FromLTRB(at.Left, at.Top, at.Right, at.Bottom)));
                    buffer.Render(window);
                }
            }
            catch (Exception) { }   // one box without its picture is better than an error window of LiveSplit
            finally { EndPaint(Handle, ref area); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PaintArea
        {
            public IntPtr Target;
            public int Erase, Left, Top, Right, Bottom, Restore, Update;
            public long Reserved1, Reserved2, Reserved3, Reserved4;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowArea { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr window, out PaintArea area);

        [DllImport("user32.dll")]
        private static extern bool EndPaint(IntPtr window, ref PaintArea area);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        protected static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string name);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, out WindowArea area);
    }

    internal sealed class TabPainter : Painter
    {
        private readonly TabControl tabs;
        private IntPtr arrows;

        public TabPainter(TabControl tabs, Look look) : base(tabs, look) { this.tabs = tabs; }

        protected override void Paint(Graphics g)
        {
            // More tabs than fit: the arrows are a window of their own
            IntPtr now = FindWindowEx(Handle, IntPtr.Zero, "msctls_updown32", null);
            if (now != arrows && now != IntPtr.Zero) FormSkin.SetWindowTheme(now, "DarkMode_Explorer", null);
            arrows = now;
            FormSkin.Behind(g, tabs);
            look.Rim(g, Rectangle.Inflate(tabs.DisplayRectangle, 4, 4));
            for (int i = 0; i < tabs.TabCount; i++)
            {
                bool chosen = i == tabs.SelectedIndex;
                Rectangle tab = tabs.GetTabRect(i);
                // Apart from each other and from the frame of the page
                Rectangle plate = Rectangle.FromLTRB(tab.Left + look.P(2), tab.Top, tab.Right - look.P(2), tab.Bottom - look.P(4));
                look.Plate(g, Part.Small, plate);
                if (!chosen)
                    using (var shade = new SolidBrush(Color.FromArgb(120, 10, 5, 2))) g.FillRectangle(shade, Rectangle.Inflate(plate, -look.P(7), -look.P(6)));
                Look.Write(g, tabs.TabPages[i].Text, tabs.Font, plate, chosen ? Look.Gold : Look.Soft,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    // A box with a list that opens
    internal sealed class ListPainter : Painter
    {
        private readonly ComboBox box;

        public ListPainter(ComboBox box, Look look) : base(box, look) { this.box = box; }

        protected override void Paint(Graphics g)
        {
            Rectangle all = box.ClientRectangle;
            int arrow = SystemInformation.VerticalScrollBarWidth, half = look.P(4);
            using (var back = new SolidBrush(Look.Input)) g.FillRectangle(back, all);
            using (var edge = new Pen(box.Focused ? Look.Gold : Look.Brass)) g.DrawRectangle(edge, 0, 0, all.Width - 1, all.Height - 1);
            int x = all.Width - arrow / 2 - 2, y = all.Height / 2 - half / 2;
            using (var gold = new SolidBrush(box.Enabled ? Look.Gold : Look.Pale)) g.FillPolygon(gold, new[] { new Point(x - half, y), new Point(x + half, y), new Point(x, y + half) });
            if (box.DropDownStyle == ComboBoxStyle.DropDownList)
                TextRenderer.DrawText(g, box.GetItemText(box.SelectedItem), box.Font, new Rectangle(3, 0, all.Width - arrow - 5, all.Height), box.Enabled ? Look.Cream : Look.Pale,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    // The menus of the right mouse button
    internal sealed class MenuSkin : ToolStripProfessionalRenderer
    {
        private readonly Look look;

        public MenuSkin(Look look)
        {
            this.look = look;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var boards = new TextureBrush(Look.Wood)) e.Graphics.FillRectangle(boards, e.AffectedBounds);
            using (var shade = new SolidBrush(Color.FromArgb(90, 8, 4, 2))) e.Graphics.FillRectangle(shade, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (var pen = new Pen(Look.Brass)) e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled) look.Plate(e.Graphics, Part.Small, new Rectangle(0, -1, e.Item.Width, e.Item.Height + 2));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? Look.Pale : e.Item.Selected ? Look.Gold : Look.Cream;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Look.Gold;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (var pen = new Pen(Look.Brass)) e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 6, y);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            int size = Math.Min(look.P(15), e.Item.Height - 2);
            look.Draw(e.Graphics, Part.TickOn, new Rectangle(e.ImageRectangle.X + (e.ImageRectangle.Width - size) / 2, (e.Item.Height - size) / 2, size, size));
        }
    }
}
