using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using R3Trainer.Core;
using R3Trainer.Rance3;
using R3Trainer.UI;

namespace R3Trainer.Tests
{
    internal static class UiSmoke
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string tempRoot = CreateTempRoot();
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string savePath = Path.Combine(tempRoot, "RANCE3SA.asd");
                byte[] original = TestFixtures.BuildSystem38Save();
                File.WriteAllBytes(savePath, original);
                File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3.exe"), new byte[] { 1 });
                File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3SA.ALD"), new byte[] { 2 });
                File.WriteAllBytes(savePath + ".bak", original);

                using (TrainerForm form = new TrainerForm())
                {
                    form.SetGameDirectoryForTest(tempRoot);
                    Assert(form.SelectSlotForTest("RANCE3SA.asd"), "界面没有加载合成槽位。");
                    Assert(form.PendingChangeCountForTest() == 0, "初始加载出现待保存改动。");
                    Assert(!form.CanSaveForTest, "无改动时保存按钮仍可用。");
                    Assert(form.CanRestoreForTest, "存在 .bak 时恢复按钮不可用。");
                    Assert(
                        TrainerForm.DestructiveDefaultButton ==
                            MessageBoxDefaultButton.Button2,
                        "高风险确认框没有默认选择否。");
                    form.SetEditorValuesForTest(65535, 0, 70);
                    Assert(form.PendingChangeCountForTest() == 2,
                        "16 位边界值被界面静默截断。");
                    form.ResetFieldsForTest();
                    Assert(form.DiagnosticIssueCountForTest == 0,
                        "合规合成存档初始体检出现误报。");

                    form.SetItemValueForTest(1, 7);
                    Assert(form.PendingChangeCountForTest() == 1,
                        "常用物品编辑没有进入待保存草稿。");
                    form.ResetFieldsForTest();
                    form.SetSettingValueForTest(3, 1);
                    Assert(form.PendingChangeCountForTest() == 1,
                        "汉化版省时开关没有进入待保存草稿。");
                    form.ResetFieldsForTest();
                    form.SelectWeaponForTest(R3CharacterId.Rance, 4);
                    Assert(form.PendingChangeCountForTest() == 3,
                        "兰斯武器选择没有只联动已核实的三个字段。");
                    Assert(form.DiagnosticIssueCountForTest == 0,
                        "合规武器联动后出现体检误报。");
                    form.SelectArmorForTest(R3CharacterId.Rance, 3);
                    Assert(form.PendingChangeCountForTest() == 5,
                        "防具选择没有联动防御力并进入草稿。");
                    form.ResetFieldsForTest();
                    form.SelectWeaponForTest(R3CharacterId.Lia, 2);
                    Assert(form.PendingChangeCountForTest() == 2,
                        "莉娅女王之鞭不应自动改写必要气力。");
                    Assert(form.DiagnosticIssueCountForTest == 1 &&
                        form.AutoFixableIssueCountForTest == 0,
                        "莉娅未核实必要气力没有列为人工确认。");
                    form.ResetFieldsForTest();
                    int maxChanged = form.ApplyMaxEquipmentForTest(false);
                    Assert(maxChanged == 1 &&
                        form.PendingChangeCountForTest() == 5,
                        "当前角色最高属性配装没有只填入草稿。");
                    Assert(form.DiagnosticIssueCountForTest == 2 &&
                        form.AutoFixableIssueCountForTest == 0,
                        "后期装备没有提示剧情分支风险。");
                    form.ResetFieldsForTest();

                    string manualPath = form.CreateManualBackupForTest("界面\n备注");
                    Assert(manualPath != null && form.BackupListCountForTest == 1,
                        "手动快照没有刷新到界面历史列表。");

                    form.SetEditorValuesForTest(999, 5, 70);
                    Assert(form.PendingChangeCountForTest() == 1, "单项改动计数错误。");
                    Assert(form.CanSaveForTest, "有合法改动时保存按钮不可用。");

                    form.SetEditorValuesForTest(999, 7, 71);
                    Assert(form.PendingChangeCountForTest() == -1, "HP 超上限没有阻止保存。");
                    Assert(!form.CanSaveForTest, "HP 非法时保存按钮仍可用。");
                    Assert(form.DiagnosticIssueCountForTest == 1 &&
                        form.AutoFixableIssueCountForTest == 1 &&
                        form.CanFixDiagnosticsForTest,
                        "HP 超限没有进入体检页的可修复列表。");
                    int repaired = form.RepairDiagnosticsForTest();
                    Assert(repaired == 1 && form.PendingChangeCountForTest() == 2,
                        "一键修复没有只更新待保存草稿。");
                    Assert(form.DiagnosticIssueCountForTest == 0,
                        "修复后体检结果没有立即刷新。");

                    form.SetEditorValuesForTest(999, 7, 69);
                    Assert(form.PendingChangeCountForTest() == 3, "三项改动计数错误。");

                    form.ResetFieldsForTest();
                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Kanami,
                        26,
                        0,
                        95,
                        425);
                    Assert(form.PendingChangeCountForTest() == 1,
                        "直接编辑等级擅自联动了经验或 HP/SP。");

                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Kanami,
                        26,
                        0,
                        99,
                        425);
                    Assert(form.PendingChangeCountForTest() == -1,
                        "升级后 HP 超过派生上限没有阻止保存。");
                    Assert(!form.CanSaveForTest, "角色字段非法时保存按钮仍可用。");

                    form.ResetFieldsForTest();
                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Shizuka,
                        35,
                        0,
                        84,
                        240);
                    Assert(!form.CanUseGrowthForTest,
                        "未入队角色的成长助手没有禁用。");

                    form.ResetFieldsForTest();
                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Rance,
                        10,
                        300,
                        70,
                        90);
                    string levelMessage = form.ApplyLevelUpForTest(R3CharacterId.Rance, 11);
                    Assert(levelMessage.IndexOf("11", StringComparison.Ordinal) >= 0,
                        "界面升级助手没有返回有效结果。");
                    Assert(form.PendingChangeCountForTest() == 5,
                        "界面升级助手联动字段数量错误。");
                    Assert(form.CanSaveForTest, "成长助手填入合法草稿后保存按钮不可用。");

                    form.ResetFieldsForTest();
                    string fillMessage = form.FillNextExperienceForTest(R3CharacterId.Rance);
                    Assert(fillMessage.IndexOf("300", StringComparison.Ordinal) >= 0,
                        "界面补足经验助手结果错误。");
                    Assert(form.PendingChangeCountForTest() == 1,
                        "补足经验只应改动一个字段。");

                    form.ResetFieldsForTest();
                    form.SetEditorValuesForTest(999, 7, 69);
                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Kanami,
                        26,
                        0,
                        95,
                        440);
                    Assert(form.PendingChangeCountForTest() == 5,
                        "基础与角色批量改动计数错误。");

                    form.ResetFieldsForTest();
                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Rance,
                        15,
                        0,
                        70,
                        90);
                    Assert(form.DiagnosticIssueCountForTest == 2 &&
                        form.AutoFixableIssueCountForTest == 2,
                        "存储显示上限不一致没有进入体检。");
                    Assert(form.RepairDiagnosticsForTest() == 2 &&
                        form.DiagnosticIssueCountForTest == 0,
                        "存储显示上限修复结果错误。");

                    form.ResetFieldsForTest();
                    form.SetEditorValuesForTest(999, 7, 69);
                    TabControl allTabs = FindTabControl(form);
                    Assert(allTabs != null && allTabs.TabPages.Count == 6,
                        "标签页数量不正确。");
                    for (int index = 0; index < allTabs.TabPages.Count; index++)
                    {
                        allTabs.SelectedIndex = index;
                        Application.DoEvents();
                    }
                    Assert(form.PendingChangeCountForTest() == 3,
                        "切换标签页后丢失了待保存改动。");

                    SaveContainer save = SaveContainer.FromBytes(original);
                    R3LoadedValues loaded = R3Profile.Read(save);
                    List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(loaded);
                    drafts[(int)R3CharacterId.Kanami].Level = 26;
                    drafts[(int)R3CharacterId.Kanami].Sp = 440;
                    List<R3FieldChange> changes = R3Profile.BuildAllChanges(
                        loaded,
                        999,
                        7,
                        drafts);
                    using (ChangePreviewDialog preview = new ChangePreviewDialog(savePath, changes))
                    {
                        Assert(preview.Controls.Count > 0, "改动预览窗口没有控件。");
                        Assert(preview.CancelButton != null, "改动预览窗口没有取消按钮。");
                        Assert(preview.CancelButton.DialogResult == DialogResult.Cancel,
                            "改动预览窗口取消按钮没有取消语义。");
                    }

                    form.ResetFieldsForTest();
                    Assert(form.PendingChangeCountForTest() == 0, "还原字段后仍有改动。");

                    if (args.Length == 2 && args[0] == "--screenshot")
                    {
                        form.SetEditorValuesForTest(999, 7, 70);
                        form.SetCharacterEditorValuesForTest(
                            R3CharacterId.Rance,
                            10,
                            300,
                            70,
                            90);
                        form.ApplyLevelUpForTest(R3CharacterId.Rance, 11);
                        form.Show();
                        Application.DoEvents();

                        string prefix = Path.GetFullPath(args[1]);
                        TabControl tabs = FindTabControl(form);
                        Assert(tabs != null && tabs.TabPages.Count == 6, "标签页数量不正确。");
                        for (int index = 0; index < tabs.TabPages.Count; index++)
                        {
                            tabs.SelectedIndex = index;
                            Application.DoEvents();
                            AssertTextFits(form);
                            string path = GetTabScreenshotPath(prefix, index);
                            using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                            {
                                form.DrawToBitmap(
                                    bitmap,
                                    new Rectangle(0, 0, form.Width, form.Height));
                                bitmap.Save(path, ImageFormat.Png);
                            }
                        }
                        form.Close();
                    }
                }

                Console.WriteLine("uiLoad=OK");
                Console.WriteLine("uiPending=OK");
                Console.WriteLine("uiCharacterGrowth=OK");
                Console.WriteLine("uiPreview=OK");
                Console.WriteLine("uiSmoke=OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex);
                return 1;
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static string GetTabScreenshotPath(string prefix, int index)
        {
            if (index == 0)
                return prefix;
            string[] suffixes =
            {
                String.Empty,
                "-character.png",
                "-equipment.png",
                "-vars.png",
                "-diagnostics.png",
                "-backup.png"
            };
            return Path.Combine(
                Path.GetDirectoryName(prefix),
                Path.GetFileNameWithoutExtension(prefix) + suffixes[index]);
        }

        private static string CreateTempRoot()
        {
            string systemTemp = Path.GetFullPath(Path.GetTempPath());
            string tempRoot = Path.GetFullPath(Path.Combine(
                systemTemp,
                "rance3-ui-smoke-" + Guid.NewGuid().ToString("N")));
            if (!tempRoot.StartsWith(systemTemp, StringComparison.OrdinalIgnoreCase))
                throw new IOException("临时目录越界。");
            Directory.CreateDirectory(tempRoot);
            return tempRoot;
        }

        private static TabControl FindTabControl(Control parent)
        {
            for (int index = 0; index < parent.Controls.Count; index++)
            {
                TabControl tabs = parent.Controls[index] as TabControl;
                if (tabs != null)
                    return tabs;
                TabControl nested = FindTabControl(parent.Controls[index]);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static void AssertTextFits(Control root)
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

                ComboBox combo = child as ComboBox;
                if (combo != null && combo.SelectedItem != null)
                {
                    Size needed = TextRenderer.MeasureText(
                        combo.SelectedItem.ToString(),
                        combo.Font,
                        Size.Empty,
                        TextFormatFlags.NoPadding);
                    if (needed.Width > combo.ClientSize.Width - 24)
                        throw new InvalidDataException("下拉框文字被裁切：" + combo.SelectedItem);
                }

                AssertTextFits(child);
            }
        }

        private static void DeleteTempRoot(string tempRoot)
        {
            if (!Directory.Exists(tempRoot))
                return;
            string systemTemp = Path.GetFullPath(Path.GetTempPath());
            string resolved = Path.GetFullPath(tempRoot);
            if (!resolved.StartsWith(systemTemp, StringComparison.OrdinalIgnoreCase))
                throw new IOException("拒绝清理异常临时目录。");
            Directory.Delete(resolved, true);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }
    }
}
