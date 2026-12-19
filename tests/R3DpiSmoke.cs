using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using R3Trainer.Core;
using R3Trainer.Rance3;
using R3Trainer.UI;

namespace R3Trainer.Tests
{
    internal static class DpiSmoke
    {
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        [DllImport("user32.dll")]
        private static extern IntPtr GetThreadDpiAwarenessContext();

        [DllImport("user32.dll")]
        private static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.Error.WriteLine("Usage: R3DpiSmoke <screenshotPrefix> <resultPath>");
                return 2;
            }

            string screenshotPrefix = args[0];
            string resultPath = args[1];
            string tempRoot = null;
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                int systemDpi = (int)GetDpiForSystem();
                int awareness = GetAwarenessFromDpiAwarenessContext(GetThreadDpiAwarenessContext());
                Require(awareness != 0, "DPI 测试进程不是 DPI 感知进程。");
                Require(systemDpi >= 96, "系统 DPI 无效。");
                double scale = systemDpi / 96.0;

                Require(DpiLayout.ScaleForDpi(115, 96) == 115, "96 DPI 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 120) == 144, "125% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 144) == 172, "150% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 168) == 201, "175% 缩放计算异常。");
                Require(DpiLayout.ScaleForDpi(115, 192) == 230, "200% 缩放计算异常。");
                VerifyScaleContract(96);
                VerifyScaleContract(120);
                VerifyScaleContract(144);
                VerifyScaleContract(168);
                VerifyScaleContract(192);

                tempRoot = CreateTempGameDirectory();
                using (TrainerForm form = new TrainerForm())
                {
                    form.SetGameDirectoryForTest(tempRoot);
                    Require(form.SelectSlotForTest("RANCE3SA.asd"), "DPI 测试没有加载合成槽位。");
                    form.SetEditorValuesForTest(999, 7, 69);
                    form.Show();
                    Application.DoEvents();

                    Require(form.AutoScaleMode == AutoScaleMode.None &&
                        form.AutoScaleDimensions == new SizeF(96F, 96F),
                        "主窗体没有使用 96 DPI 设计基准的手工缩放。");
                    Require(form.Text == "兰斯3 存档修改器 1.2.0",
                        "主窗体标题没有与 R2 的版本格式对齐：" + form.Text);
                    RequireNear(form.ClientSize.Width, (int)Math.Round(860 * scale), 5, "主窗体宽度");
                    RequireNear(form.ClientSize.Height, (int)Math.Round(650 * scale), 5, "主窗体高度");

                    int windowDpi = (int)GetDpiForWindow(form.Handle);
                    Require(windowDpi > 0, "主窗体 DPI 无效。");
                    RequireNear(windowDpi, systemDpi, 2, "主窗体 DPI");

                    TableLayoutPanel shell = form.Controls[0] as TableLayoutPanel;
                    Require(shell != null, "主窗体根布局不是 TableLayoutPanel。");
                    Control top = shell.GetControlFromPosition(0, 0);
                    TabControl tabs = shell.GetControlFromPosition(0, 1) as TabControl;
                    Control bottom = shell.GetControlFromPosition(0, 2);
                    Require(top != null && tabs != null && bottom != null, "主窗体三段布局不完整。");
                    Require(
                        tabs.TabPages[0].Text == "常用" &&
                        tabs.TabPages[1].Text == "角色" &&
                        tabs.TabPages[2].Text == "装备与属性" &&
                        tabs.TabPages.Count == 7 &&
                        tabs.TabPages[3].Text == "剧情物品" &&
                        tabs.TabPages[4].Text == "体检与进度" &&
                        tabs.TabPages[5].Text == "高级变量" &&
                        tabs.TabPages[6].Text == "备份与恢复",
                        "标签页名称或顺序不正确。");
                    Require(top.Bottom <= tabs.Top + 1, "顶部区域与标签页发生重叠。");
                    Require(tabs.Bottom <= bottom.Top + 1, "标签页与底部按钮区发生重叠。");
                    RequireNear(top.Height, (int)Math.Round(106 * scale), 4, "顶部区域高度");
                    RequireNear(bottom.Height, (int)Math.Round(54 * scale), 4, "底部区域高度");

                    for (int index = 0; index < tabs.TabPages.Count; index++)
                    {
                        tabs.SelectedIndex = index;
                        form.Refresh();
                        Application.DoEvents();
                    }
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();

                    NumericUpDown money = GetPrivateField<NumericUpDown>(form, "numMoney");
                    NumericUpDown herb = GetPrivateField<NumericUpDown>(form, "numHealingHerb");
                    Require(
                        money.Width >= (int)Math.Round(180 * scale) &&
                        herb.Width >= (int)Math.Round(55 * scale),
                        "基础资源输入框宽度不足。");
                    Button partyVitals =
                        GetPrivateField<Button>(form, "btnPartyVitalsFull");
                    Button money9999 =
                        GetPrivateField<Button>(form, "btnMoney9999");
                    Button money50000 =
                        GetPrivateField<Button>(form, "btnMoney50000");
                    NumericUpDown bulkQuantity =
                        GetPrivateField<NumericUpDown>(
                            form,
                            "numBulkItemQuantity");
                    Button bulkItems =
                        GetPrivateField<Button>(form, "btnBulkItems");
                    Require(
                        partyVitals.Width >=
                            (int)Math.Round(180 * scale) &&
                        money9999.Width >=
                            (int)Math.Round(80 * scale) &&
                        money50000.Width >=
                            (int)Math.Round(80 * scale) &&
                        bulkQuantity.Width >=
                            (int)Math.Round(60 * scale) &&
                        bulkItems.Width >=
                            (int)Math.Round(85 * scale),
                        String.Format(
                            "快捷草稿控件宽度不足：party={0} money={1}/{2} qty={3} bulk={4}",
                            partyVitals.Width,
                            money9999.Width,
                            money50000.Width,
                            bulkQuantity.Width,
                            bulkItems.Width));
                    Require(
                        bulkQuantity.Value == 99,
                        "消耗品批量目标默认值不是 99。");

                    tabs.SelectedIndex = 1;
                    Application.DoEvents();

                    ComboBox characters = GetPrivateField<ComboBox>(form, "cboCharacter");
                    Require(
                        characters.Width >= (int)Math.Round(400 * scale),
                        "角色下拉框宽度不足：" + characters.Width);
                    NumericUpDown charLevel = GetPrivateField<NumericUpDown>(form, "numCharLevel");
                    NumericUpDown charExp = GetPrivateField<NumericUpDown>(form, "numCharExp");
                    NumericUpDown charHp = GetPrivateField<NumericUpDown>(form, "numCharHp");
                    NumericUpDown charSp = GetPrivateField<NumericUpDown>(form, "numCharSp");
                    Require(
                        charLevel.Width >= (int)Math.Round(200 * scale) &&
                        charExp.Width >= (int)Math.Round(200 * scale) &&
                        charHp.Width >= (int)Math.Round(200 * scale) &&
                        charSp.Width >= (int)Math.Round(200 * scale),
                        String.Format(
                            "角色输入框宽度不足：{0}/{1}/{2}/{3}",
                            charLevel.Width,
                            charExp.Width,
                            charHp.Width,
                            charSp.Width));
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();

                    tabs.SelectedIndex = 2;
                    Application.DoEvents();
                    ComboBox equipWeapon = GetPrivateField<ComboBox>(form, "cboEquipWeapon");
                    ComboBox equipArmor = GetPrivateField<ComboBox>(form, "cboEquipArmor");
                    ListView equipDetails = GetPrivateField<ListView>(form, "listEquipmentDetails");
                    Require(
                        equipWeapon.Width >= (int)Math.Round(400 * scale) &&
                        equipArmor.Width >= (int)Math.Round(400 * scale),
                        String.Format(
                            "装备下拉框宽度不足：{0}/{1}",
                            equipWeapon.Width,
                            equipArmor.Width));
                    Require(
                        equipDetails.Columns.Count == 4 &&
                        equipDetails.Columns[3].Width >= (int)Math.Round(200 * scale),
                        "装备详情列表列宽不足。");
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();

                    tabs.SelectedIndex = 3;
                    Application.DoEvents();
                    ComboBox[] storyInputs =
                        GetPrivateField<ComboBox[]>(form, "storyInputs");
                    bool storyWidthsValid = storyInputs.Length == 12;
                    for (int index = 0; index < storyInputs.Length; index++)
                    {
                        if (storyInputs[index].Width <
                            (int)Math.Round(180 * scale))
                        {
                            storyWidthsValid = false;
                            break;
                        }
                    }
                    TextBox storyDetail =
                        GetPrivateField<TextBox>(form, "txtStoryDetail");
                    Require(
                        storyWidthsValid &&
                        storyDetail.Width >= (int)Math.Round(760 * scale),
                        "剧情物品控件宽度不足。");
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();

                    tabs.SelectedIndex = 5;
                    Application.DoEvents();
                    NumericUpDown advIndex =
                        GetPrivateField<NumericUpDown>(form, "numAdvIndex");
                    NumericUpDown advValue =
                        GetPrivateField<NumericUpDown>(form, "numAdvValue");
                    Button advRead =
                        GetPrivateField<Button>(form, "btnAdvRead");
                    Button advWrite =
                        GetPrivateField<Button>(form, "btnAdvWrite");
                    Label advDraft =
                        GetPrivateField<Label>(form, "lblAdvDraft");
                    RequireNear(
                        advIndex.Width,
                        (int)Math.Round(76 * scale),
                        3,
                        "高级变量索引框宽度");
                    RequireNear(
                        advValue.Width,
                        (int)Math.Round(74 * scale),
                        3,
                        "高级变量新值框宽度");
                    RequireNear(
                        advRead.Width,
                        (int)Math.Round(78 * scale),
                        3,
                        "高级变量读取按钮宽度");
                    RequireNear(
                        advWrite.Width,
                        (int)Math.Round(140 * scale),
                        3,
                        "高级变量写入按钮宽度");
                    Require(
                        advDraft.Width >= (int)Math.Round(650 * scale) &&
                        advDraft.Height >= (int)Math.Round(24 * scale),
                        "高级变量草稿状态区域尺寸不足。");
                    tabs.SelectedIndex = 0;
                    Application.DoEvents();

                    Button save = GetPrivateField<Button>(form, "btnSave");
                    Button restore = GetPrivateField<Button>(form, "btnRestore");
                    Button reset = GetPrivateField<Button>(form, "btnReset");
                    Button browse = GetPrivateField<Button>(form, "btnBrowse");
                    Button reload = GetPrivateField<Button>(form, "btnLoadSlot");
                    Button levelUp = GetPrivateField<Button>(form, "btnLevelUp");
                    Button levelTo = GetPrivateField<Button>(form, "btnLevelTo");
                    Button fillExp = GetPrivateField<Button>(form, "btnFillExp");
                    RequireNear(save.Width, (int)Math.Round(108 * scale), 2, "保存按钮宽度");
                    RequireNear(restore.Width, (int)Math.Round(116 * scale), 2, "恢复按钮宽度");
                    RequireNear(reset.Width, (int)Math.Round(100 * scale), 2, "还原按钮宽度");
                    RequireNear(browse.Width, (int)Math.Round(105 * scale), 2, "浏览按钮宽度");
                    RequireNear(reload.Width, (int)Math.Round(105 * scale), 2, "重新读取按钮宽度");
                    RequireNear(levelUp.Width, (int)Math.Round(116 * scale), 2, "升一级按钮宽度");
                    RequireNear(levelTo.Width, (int)Math.Round(116 * scale), 2, "升到目标等级按钮宽度");
                    RequireNear(fillExp.Width, (int)Math.Round(136 * scale), 2, "补足经验按钮宽度");
                    Require(save.Text == "应用并保存", "保存按钮文案没有与 R2 对齐。");
                    Require(restore.Text == "撤销上次备份", "恢复按钮文案没有与 R2 对齐。");
                    Require(reset.Text == "还原字段", "还原按钮文案异常。");
                    Require(browse.Text == "浏览...", "浏览按钮文案没有与 R2 对齐。");
                    Require(reload.Text == "重新读取", "重新读取按钮文案没有与 R2 对齐。");

                    ComboBox slots = GetPrivateField<ComboBox>(form, "cboSlots");
                    Require(
                        slots.Width >= (int)Math.Round(560 * scale),
                        "槽位下拉框宽度不足：" + slots.Width);

                    ListView vars = GetPrivateField<ListView>(form, "listVars");
                    RequireNear(vars.Columns[0].Width, (int)Math.Round(110 * scale), 2, "变量列表首列宽度");
                    RequireNear(vars.Columns[1].Width, (int)Math.Round(100 * scale), 2, "变量列表值列宽度");
                    ListView diagnostics = GetPrivateField<ListView>(form, "listDiagnostics");
                    Require(
                        diagnostics.Columns.Count == 3 &&
                        diagnostics.Columns[0].Width >= (int)Math.Round(100 * scale) &&
                        diagnostics.Columns[1].Width >= (int)Math.Round(100 * scale) &&
                        diagnostics.Columns[2].Width >= (int)Math.Round(220 * scale),
                        "体检列表列宽不足。");
                    ListView backups = GetPrivateField<ListView>(form, "lvBackups");
                    Require(
                        backups.Columns.Count == 4 &&
                        backups.Columns[0].Width >= (int)Math.Round(150 * scale) &&
                        backups.Columns[1].Width >= (int)Math.Round(58 * scale) &&
                        backups.Columns[2].Width >= (int)Math.Round(72 * scale) &&
                        backups.Columns[3].Width >= (int)Math.Round(160 * scale),
                        "备份历史列表列宽不足。");
                    Button fixDiagnostics = GetPrivateField<Button>(form, "btnFixDiagnostics");
                    Button restoreSnapshot = GetPrivateField<Button>(form, "btnRestoreSnapshot");
                    Require(
                        fixDiagnostics.Width >= (int)Math.Round(140 * scale) &&
                        restoreSnapshot.Width == (int)Math.Round(150 * scale),
                        String.Format(
                            "体检或快照操作按钮宽度不足：fix={0} restore={1} scale={2}",
                            fixDiagnostics.Width,
                            restoreSnapshot.Width,
                            scale));

                    VerifyVisibleChildren(form, "Form");
                    int originalTab = tabs.SelectedIndex;
                    for (int index = 0; index < tabs.TabPages.Count; index++)
                    {
                        tabs.SelectedIndex = index;
                        form.Refresh();
                        Application.DoEvents();
                        VerifyVisibleChildren(tabs.TabPages[index], "Tab" + index);
                        VerifyTextFits(tabs.TabPages[index]);
                        SaveControl(form, screenshotPrefix + "-tab" + index + ".png");
                    }
                    tabs.SelectedIndex = originalTab;

                    SaveContainer saveData = SaveContainer.FromBytes(
                        File.ReadAllBytes(Path.Combine(tempRoot, "RANCE3SA.asd")));
                    R3LoadedValues loaded = R3Profile.Read(saveData);
                    List<R3FieldChange> changes = R3Profile.BuildChanges(loaded, 999, 7, 69);
                    using (ChangePreviewDialog preview = new ChangePreviewDialog(
                        Path.Combine(tempRoot, "RANCE3SA.asd"),
                        changes))
                    {
                        preview.Show();
                        Application.DoEvents();
                        Require(preview.AutoScaleMode == AutoScaleMode.None &&
                            preview.AutoScaleDimensions == new SizeF(96F, 96F),
                            "改动预览没有使用 96 DPI 设计基准的手工缩放。");
                        RequireNear(
                            preview.ClientSize.Width,
                            (int)Math.Round(650 * scale),
                            4,
                            "改动预览宽度");
                        RequireNear(
                            preview.ClientSize.Height,
                            (int)Math.Round(460 * scale),
                            4,
                            "改动预览高度");

                        ListView changeList = FindFirst<ListView>(preview);
                        Require(changeList != null, "改动预览缺少列表。");
                        RequireNear(
                            changeList.Columns[0].Width,
                            (int)Math.Round(250 * scale),
                            2,
                            "改动预览项目列宽");
                        Button previewCancel = FindButton(preview, "取消");
                        Button previewOk = FindButton(preview, "写入存档");
                        Require(previewCancel != null && previewOk != null, "改动预览缺少操作按钮。");
                        RequireNear(
                            previewCancel.Width,
                            (int)Math.Round(84 * scale),
                            2,
                            "改动预览取消按钮宽度");
                        RequireNear(
                            previewOk.Width,
                            (int)Math.Round(104 * scale),
                            2,
                            "改动预览写入按钮宽度");
                        VerifyVisibleChildren(preview, "Preview");
                        VerifyTextFits(preview);
                        SaveControl(preview, screenshotPrefix + "-preview.png");
                        preview.Close();
                    }

                    File.WriteAllText(
                        resultPath,
                        String.Format(
                            "dpi.layout=OK\r\nawareness={0}\r\nsystemDpi={1}\r\nwindowDpi={2}\r\nclient={3}",
                            awareness,
                            systemDpi,
                            windowDpi,
                            form.ClientSize));
                }
                return 0;
            }
            catch (Exception ex)
            {
                File.WriteAllText(resultPath, "FAILED: " + ex.Message);
                return 1;
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static void VerifyScaleContract(int dpi)
        {
            double scale = dpi / 96.0;
            int[] logicalValues =
            {
                860, 650, 106, 54, 180, 108, 105, 110, 250, 84,
                116, 116, 136, 160, 230, 122, 142, 168, 150, 100, 96, 172,
                70, 58, 190, 224, 82, 90, 200
            };
            for (int index = 0; index < logicalValues.Length; index++)
            {
                int logical = logicalValues[index];
                int expected = (int)Math.Round(logical * scale);
                int actual = DpiLayout.ScaleForDpi(logical, dpi);
                if (actual != expected)
                {
                    throw new InvalidDataException(String.Format(
                        "{0} DPI 缩放契约失败：logical={1} actual={2} expected={3}",
                        dpi,
                        logical,
                        actual,
                        expected));
                }
            }
        }

        private static string CreateTempGameDirectory()
        {
            string systemTemp = Path.GetFullPath(Path.GetTempPath());
            string tempRoot = Path.GetFullPath(Path.Combine(
                systemTemp,
                "rance3-dpi-smoke-" + Guid.NewGuid().ToString("N")));
            if (!tempRoot.StartsWith(systemTemp, StringComparison.OrdinalIgnoreCase))
                throw new IOException("临时目录越界。");
            Directory.CreateDirectory(tempRoot);
            File.WriteAllBytes(
                Path.Combine(tempRoot, "RANCE3SA.asd"),
                TestFixtures.BuildSystem38Save());
            File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3.exe"), new byte[] { 1 });
            File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3SA.ALD"), new byte[] { 2 });
            return tempRoot;
        }

        private static void DeleteTempRoot(string tempRoot)
        {
            if (String.IsNullOrEmpty(tempRoot) || !Directory.Exists(tempRoot))
                return;
            string systemTemp = Path.GetFullPath(Path.GetTempPath());
            string resolved = Path.GetFullPath(tempRoot);
            if (!resolved.StartsWith(systemTemp, StringComparison.OrdinalIgnoreCase))
                throw new IOException("拒绝清理异常临时目录。");
            Directory.Delete(resolved, true);
        }

        private static T GetPrivateField<T>(object instance, string name) where T : class
        {
            FieldInfo field = instance.GetType().GetField(
                name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null, "缺少字段：" + name);
            T value = field.GetValue(instance) as T;
            Require(value != null, "字段为空：" + name);
            return value;
        }

        private static T FindFirst<T>(Control parent) where T : Control
        {
            for (int index = 0; index < parent.Controls.Count; index++)
            {
                T direct = parent.Controls[index] as T;
                if (direct != null)
                    return direct;
                T nested = FindFirst<T>(parent.Controls[index]);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static Button FindButton(Control parent, string text)
        {
            for (int index = 0; index < parent.Controls.Count; index++)
            {
                Button button = parent.Controls[index] as Button;
                if (button != null && button.Text == text)
                    return button;
                Button nested = FindButton(parent.Controls[index], text);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static void SaveControl(Control control, string path)
        {
            using (Bitmap bitmap = new Bitmap(control.Width, control.Height))
            {
                control.DrawToBitmap(bitmap, new Rectangle(Point.Empty, control.Size));
                bitmap.Save(path, ImageFormat.Png);
            }
        }

        private static void VerifyVisibleChildren(Control parent, string path)
        {
            for (int index = 0; index < parent.Controls.Count; index++)
            {
                Control child = parent.Controls[index];
                if (!child.Visible)
                    continue;

                string childPath = path + "/" + child.GetType().Name;
                Require(child.Width > 0 && child.Height > 0, "控件尺寸为零：" + childPath);
                if (child.Left < 0 || child.Top < 0 ||
                    child.Right > parent.ClientSize.Width + 1 ||
                    child.Bottom > parent.ClientSize.Height + 1)
                {
                    throw new InvalidDataException(String.Format(
                        "控件超出父容器：{0} bounds={1} parent={2}",
                        childPath,
                        child.Bounds,
                        parent.ClientSize));
                }
                VerifyVisibleChildren(child, childPath);
            }
        }

        private static void VerifyTextFits(Control root)
        {
            for (int index = 0; index < root.Controls.Count; index++)
            {
                Control child = root.Controls[index];
                if (!child.Visible)
                    continue;

                Label label = child as Label;
                if (label != null && label.Text.Length > 0)
                {
                    Size needed = TextRenderer.MeasureText(
                        label.Text,
                        label.Font,
                        new Size(Math.Max(1, label.ClientSize.Width), Int32.MaxValue),
                        TextFormatFlags.WordBreak);
                    if (needed.Height > label.ClientSize.Height + 2)
                    {
                        throw new InvalidDataException(
                            "标签文字被裁切：" + label.Text + " needed=" + needed +
                            " client=" + label.ClientSize);
                    }
                }

                Button button = child as Button;
                if (button != null && button.Text.Length > 0)
                {
                    Size needed = TextRenderer.MeasureText(
                        button.Text,
                        button.Font,
                        Size.Empty,
                        TextFormatFlags.NoPadding);
                    if (needed.Width > button.ClientSize.Width - 2 ||
                        needed.Height > button.ClientSize.Height - 2)
                    {
                        throw new InvalidDataException("按钮文字被裁切：" + button.Text);
                    }
                }

                VerifyTextFits(child);
            }
        }

        private static void RequireNear(int actual, int expected, int tolerance, string label)
        {
            Require(Math.Abs(actual - expected) <= tolerance, String.Format(
                "{0} 缩放异常：actual={1} expected={2} tolerance={3}",
                label,
                actual,
                expected,
                tolerance));
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }
    }
}

