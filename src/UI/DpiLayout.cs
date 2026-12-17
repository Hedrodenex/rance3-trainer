using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace R3Trainer.UI
{
    internal static class DpiLayout
    {
        public const float DesignDpi = 96F;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        public static void PrepareForm(Form form)
        {
            form.AutoScaleDimensions = new SizeF(DesignDpi, DesignDpi);
            form.AutoScaleMode = AutoScaleMode.None;
        }

        public static void ApplyToForm(Form form)
        {
            ApplyToForm(form, GetDpi(form));
        }

        internal static void ApplyToForm(Form form, int dpi)
        {
            if (form == null)
                return;
            float scale = dpi / DesignDpi;
            if (Math.Abs(scale - 1F) < 0.001F)
                return;

            SuspendTree(form);
            try
            {
                ScaleTree(form, scale);
            }
            finally
            {
                ResumeTree(form);
            }
            form.PerformLayout();
        }

        public static int ScaleLogical(Control control, int logicalPixels)
        {
            return ScaleForDpi(logicalPixels, GetDpi(control));
        }

        internal static int ScaleForDpi(int logicalPixels, int dpi)
        {
            if (dpi <= 0)
                dpi = 96;
            return (int)Math.Round(logicalPixels * (dpi / DesignDpi));
        }

        private static int GetDpi(Control control)
        {
            Control current = control;
            while (current != null && !current.IsHandleCreated)
                current = current.Parent;

            int dpi = 0;
            if (current != null)
            {
                try
                {
                    dpi = (int)GetDpiForWindow(current.Handle);
                }
                catch (EntryPointNotFoundException)
                {
                    dpi = 0;
                }
                catch (DllNotFoundException)
                {
                    dpi = 0;
                }
            }
            if (dpi <= 0)
            {
                try
                {
                    dpi = (int)GetDpiForSystem();
                }
                catch (EntryPointNotFoundException)
                {
                    using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                        dpi = (int)Math.Round(graphics.DpiX);
                }
                catch (DllNotFoundException)
                {
                    using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
                        dpi = (int)Math.Round(graphics.DpiX);
                }
            }
            if (dpi <= 0)
                dpi = 96;
            return dpi;
        }

        private static int ScaleInt(int value, float scale)
        {
            return (int)Math.Round(value * scale);
        }

        private static Size ScaleSize(Size size, float scale)
        {
            if (size.IsEmpty)
                return size;
            return new Size(ScaleInt(size.Width, scale), ScaleInt(size.Height, scale));
        }

        private static Padding ScalePadding(Padding padding, float scale)
        {
            if (padding.All == 0)
                return padding;
            return new Padding(
                ScaleInt(padding.Left, scale),
                ScaleInt(padding.Top, scale),
                ScaleInt(padding.Right, scale),
                ScaleInt(padding.Bottom, scale));
        }

        private static void SuspendTree(Control control)
        {
            control.SuspendLayout();
            for (int index = 0; index < control.Controls.Count; index++)
                SuspendTree(control.Controls[index]);
        }

        private static void ResumeTree(Control control)
        {
            for (int index = 0; index < control.Controls.Count; index++)
                ResumeTree(control.Controls[index]);
            control.ResumeLayout(false);
        }

        private static bool HasInternalChildren(Control control)
        {
            return control is NumericUpDown
                || control is ComboBox
                || control is TextBoxBase
                || control is ListView
                || control is ButtonBase
                || control is Label;
        }

        private static void ScaleTree(Control control, float scale)
        {
            TableLayoutPanel table = control as TableLayoutPanel;
            if (table != null)
            {
                for (int index = 0; index < table.ColumnStyles.Count; index++)
                {
                    ColumnStyle column = table.ColumnStyles[index];
                    if (column.SizeType == SizeType.Absolute)
                        column.Width *= scale;
                }
                for (int index = 0; index < table.RowStyles.Count; index++)
                {
                    RowStyle row = table.RowStyles[index];
                    if (row.SizeType == SizeType.Absolute)
                        row.Height *= scale;
                }
            }

            control.Padding = ScalePadding(control.Padding, scale);
            Form form = control as Form;
            if (form != null)
            {
                form.ClientSize = ScaleSize(form.ClientSize, scale);
                if (!form.MinimumSize.IsEmpty)
                    form.MinimumSize = ScaleSize(form.MinimumSize, scale);
                if (!form.MaximumSize.IsEmpty)
                    form.MaximumSize = ScaleSize(form.MaximumSize, scale);
            }
            else
            {
                control.Margin = ScalePadding(control.Margin, scale);
                if (!control.MinimumSize.IsEmpty)
                    control.MinimumSize = ScaleSize(control.MinimumSize, scale);
                if (!control.MaximumSize.IsEmpty)
                    control.MaximumSize = ScaleSize(control.MaximumSize, scale);
                ScaleControlBounds(control, scale);
                ScaleSpecialMetrics(control, scale);
            }

            if (!HasInternalChildren(control))
            {
                for (int index = 0; index < control.Controls.Count; index++)
                    ScaleTree(control.Controls[index], scale);
            }
        }

        private static void ScaleControlBounds(Control control, float scale)
        {
            if (control is TabPage || control.Dock == DockStyle.Fill)
                return;
            if (control.Dock == DockStyle.Top || control.Dock == DockStyle.Bottom)
            {
                control.Height = ScaleInt(control.Height, scale);
                return;
            }
            if (control.Dock == DockStyle.Left || control.Dock == DockStyle.Right)
            {
                control.Width = ScaleInt(control.Width, scale);
                return;
            }
            if (control.AutoSize)
            {
                control.Location = new Point(
                    ScaleInt(control.Left, scale),
                    ScaleInt(control.Top, scale));
                TextBoxBase text = control as TextBoxBase;
                if (text != null)
                    text.Width = ScaleInt(text.Width, scale);
                return;
            }
            control.Bounds = new Rectangle(
                ScaleInt(control.Left, scale),
                ScaleInt(control.Top, scale),
                ScaleInt(control.Width, scale),
                ScaleInt(control.Height, scale));
        }

        private static void ScaleSpecialMetrics(Control control, float scale)
        {
            ListView list = control as ListView;
            if (list != null)
            {
                for (int index = 0; index < list.Columns.Count; index++)
                    list.Columns[index].Width = ScaleInt(list.Columns[index].Width, scale);
            }
        }
    }
}

