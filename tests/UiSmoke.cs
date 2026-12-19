using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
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
                File.WriteAllBytes(
                    Path.Combine(tempRoot, "RANCE3SB.asd"),
                    original);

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

                    form.ApplyMoneyPresetForTest(9999);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.CanSaveForTest,
                        "金钱快捷预设没有进入待保存草稿。");
                    form.ApplyMoneyPresetForTest(50000);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.CanSaveForTest,
                        "第二个金钱快捷预设没有替换同一个草稿目标。");
                    form.ResetFieldsForTest();

                    int bulkChanged = form.ApplyBulkItemQuantityForTest(99);
                    Assert(
                        bulkChanged == 8 &&
                        form.PendingChangeCountForTest() == 8 &&
                        form.ItemValueForTest(0) == 99 &&
                        form.ItemValueForTest(7) == 99,
                        "数量型消耗品批量填入结果错误。");
                    Assert(
                        form.ItemValueForTest(5) == 0 &&
                        form.ItemValueForTest(6) == 0 &&
                        form.ItemValueForTest(10) == 0 &&
                        form.ItemValueForTest(11) == 0,
                        "批量操作改写了布尔或特殊机制道具。");
                    form.ResetFieldsForTest();

                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Rance,
                        11,
                        0,
                        1,
                        1);
                    string partySkipped;
                    int partyChanged =
                        form.FillPartyVitalsForTest(out partySkipped);
                    R3CharacterDef partyDefinition =
                        R3Profile.GetCharacterDefinition(R3CharacterId.Rance);
                    int expectedPartyHp =
                        (int)partyDefinition.CalculateHpMax(11);
                    int expectedPartySp =
                        (int)partyDefinition.CalculateSpMax(11);
                    Assert(
                        partyChanged >= 1 &&
                        partySkipped.Length == 0 &&
                        form.CharacterDraftHpForTest(R3CharacterId.Rance) ==
                            expectedPartyHp &&
                        form.CharacterDraftSpForTest(R3CharacterId.Rance) ==
                            expectedPartySp &&
                        form.PendingChangeCountForTest() == 5,
                        String.Format(
                            "全队回满联动异常：changed={0} skipped={1} hp={2} sp={3} pending={4}",
                            partyChanged,
                            partySkipped,
                            form.CharacterDraftHpForTest(R3CharacterId.Rance),
                            form.CharacterDraftSpForTest(R3CharacterId.Rance),
                            form.PendingChangeCountForTest()));
                    Assert(
                        form.DiagnosticIssueCountForTest == 0,
                        "全队回满后出现误报体检问题。");
                    form.ResetFieldsForTest();

                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Shizuka,
                        35,
                        0,
                        1,
                        240);
                    partyChanged = form.FillPartyVitalsForTest(out partySkipped);
                    Assert(
                        partyChanged == 0 &&
                        form.CharacterDraftHpForTest(R3CharacterId.Shizuka) == 1,
                        "全队回满修改了未入队角色。");
                    form.ResetFieldsForTest();

                    form.SetCharacterEditorValuesForTest(
                        R3CharacterId.Rance,
                        65535,
                        0,
                        0,
                        0);
                    partyChanged = form.FillPartyVitalsForTest(out partySkipped);
                    Assert(
                        partyChanged == 0 &&
                        partySkipped.IndexOf("兰斯", StringComparison.Ordinal) >= 0,
                        "全队回满没有跳过非法等级角色。");
                    form.ResetFieldsForTest();

                    form.SetItemValueForTest(1, 7);
                    Assert(form.PendingChangeCountForTest() == 1,
                        "常用物品编辑没有进入待保存草稿。");
                    form.ResetFieldsForTest();
                    form.SetSettingValueForTest(3, 1);
                    Assert(form.PendingChangeCountForTest() == 1,
                        "汉化版省时开关没有进入待保存草稿。");
                    form.ResetFieldsForTest();
                    int riskStoryIndex = -1;
                    for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
                    {
                        if (R3StoryItemCatalog.Fields[index].IsRisky)
                        {
                            riskStoryIndex = index;
                            break;
                        }
                    }
                    Assert(riskStoryIndex >= 0, "剧情物品目录没有风险项。");
                    form.SetStoryValueForTest(riskStoryIndex, 1);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.PendingWarningCountForTest() == 1 &&
                        form.PendingRequiresStoryConfirmationForTest(),
                        "剧情物品风险选择没有进入草稿或生成警告。");
                    form.ResetFieldsForTest();
                    form.SetStoryValueForTest(0, 1);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.PendingWarningCountForTest() == 0 &&
                        form.PendingRequiresStoryConfirmationForTest(),
                        "普通剧情物品选择产生了误报或没有进入草稿。");
                    form.ResetFieldsForTest();
                    int unknownVariableIndex = 0;
                    while (R3Profile.GetKnownLabel(unknownVariableIndex).Length > 0)
                        unknownVariableIndex++;
                    form.SetAdvancedVariableForTest(unknownVariableIndex, 7);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.PendingWarningCountForTest() == 1 &&
                        !form.PendingRequiresStoryConfirmationForTest(),
                        "未知高级变量没有进入草稿或生成警告。");
                    form.ResetFieldsForTest();
                    form.SetAdvancedVariableForTest(254, 1);
                    Assert(
                        form.PendingChangeCountForTest() == 1 &&
                        form.PendingRequiresStoryConfirmationForTest(),
                        "高级变量修改剧情物品时没有触发剧情确认。");
                    form.ResetFieldsForTest();
                    Assert(
                        form.PendingChangeCountForTest() == 0,
                        "还原字段没有清除高级变量草稿。");
                    form.SetEditorValuesForTest(999, 5, 70);
                    bool duplicateRejected = false;
                    try
                    {
                        form.SetAdvancedVariableForTest(R3Profile.Money, 1000);
                    }
                    catch (InvalidDataException)
                    {
                        duplicateRejected = true;
                    }
                    Assert(
                        duplicateRejected &&
                        form.PendingChangeCountForTest() == 1,
                        "高级变量没有拒绝已在普通页面修改的同一目标。");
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
                    string invalidSnapshot = Path.Combine(
                        BackupHistory.GetBackupDirectory(savePath),
                        "manual-29990101-000000-000.asd");
                    byte[] incomplete = TestFixtures.BuildSystem38Save();
                    int pageOffset = BitConverter.ToInt32(
                        incomplete,
                        SaveContainer.VarSysOffset);
                    incomplete[pageOffset] = 20;
                    incomplete[pageOffset + 1] = 0;
                    incomplete[pageOffset + 2] = 0;
                    incomplete[pageOffset + 3] = 0;
                    File.WriteAllBytes(invalidSnapshot, incomplete);
                    form.RefreshBackupsForTest();
                    Assert(form.BackupListCountForTest == 2,
                        "损坏快照没有出现在界面历史列表。");

                    BindingFlags privateInstance =
                        BindingFlags.Instance | BindingFlags.NonPublic;
                    ListView backups = (ListView)typeof(TrainerForm)
                        .GetField("lvBackups", privateInstance)
                        .GetValue(form);
                    TextBox backupNote = (TextBox)typeof(TrainerForm)
                        .GetField("txtBackupNote", privateInstance)
                        .GetValue(form);
                    Button saveBackupNote = (Button)typeof(TrainerForm)
                        .GetField("btnSaveNote", privateInstance)
                        .GetValue(form);
                    Button restoreBackup = (Button)typeof(TrainerForm)
                        .GetField("btnRestoreSnapshot", privateInstance)
                        .GetValue(form);
                    ListViewItem corruptItem = null;
                    for (int index = 0; index < backups.Items.Count; index++)
                    {
                        if (backups.Items[index].SubItems[1].Text == "损坏")
                        {
                            corruptItem = backups.Items[index];
                            break;
                        }
                    }
                    Assert(corruptItem != null &&
                        corruptItem.SubItems[3].Text.StartsWith(
                            "无法读取：",
                            StringComparison.Ordinal),
                        "损坏快照没有显示类型和具体原因。");
                    corruptItem.Selected = true;
                    MethodInfo updateButtons = typeof(TrainerForm).GetMethod(
                        "UpdateHistoryButtons",
                        privateInstance,
                        null,
                        Type.EmptyTypes,
                        null);
                    updateButtons.Invoke(form, null);
                    Assert(!backupNote.Enabled &&
                        !saveBackupNote.Enabled &&
                        !restoreBackup.Enabled,
                        "损坏快照仍允许编辑备注或恢复。");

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
                    Assert(allTabs != null && allTabs.TabPages.Count == 7,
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

                    Assert(!form.HasUnsavedChangesForTest(), "刚加载存档时不应有未保存改动。");
                    form.SetEditorValuesForTest(999, 7, 70);
                    Assert(form.HasUnsavedChangesForTest(), "修改后没有识别出未保存改动。");
                    form.ResetFieldsForTest();
                    Assert(!form.HasUnsavedChangesForTest(), "还原字段后仍保留未保存状态。");

                    form.SetEditorValuesForTest(999, 7, 71);
                    Assert(form.PendingChangeCountForTest() == -1 &&
                        form.HasUnsavedChangesForTest(), "非法输入没有按未保存草稿处理。");
                    form.ResetFieldsForTest();

                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    form.SetEditorValuesForTest(999, 7, 70);
                    Assert(!form.SelectSlotForTest("RANCE3SB.asd"),
                        "取消槽位切换后仍加载了目标存档。");
                    Assert(
                        form.SelectedSlotFileNameForTest == "RANCE3SA.asd" &&
                        form.HasUnsavedChangesForTest(),
                        "取消槽位切换后没有恢复旧槽位或草稿。");

                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    Assert(form.SelectSlotForTest("RANCE3SB.asd"),
                        "放弃改动后没有完成槽位切换。");
                    Assert(!form.HasUnsavedChangesForTest() &&
                        form.PendingChangeCountForTest() == 0,
                        "放弃改动后草稿状态仍然存在。");
                    Assert(form.SelectSlotForTest("RANCE3SA.asd"),
                        "干净状态下无法切回原槽位。");

                    form.SetEditorValuesForTest(999, 7, 70);
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    form.ReloadForTest();
                    Assert(form.HasUnsavedChangesForTest(),
                        "取消重新读取后丢失了草稿。");

                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    form.ReloadForTest();
                    Assert(!form.HasUnsavedChangesForTest() &&
                        form.PendingChangeCountForTest() == 0,
                        "放弃改动后重新读取没有恢复基线。");

                    form.SetEditorValuesForTest(999, 7, 70);
                    bool saveCalled = false;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Save);
                    form.SetSaveForUnsavedPromptForTest(delegate
                    {
                        saveCalled = true;
                        return false;
                    });
                    form.ReloadForTest();
                    Assert(saveCalled && form.HasUnsavedChangesForTest(),
                        "保存失败后仍继续执行了重新读取。");

                    saveCalled = false;
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Save);
                    form.SetSaveForUnsavedPromptForTest(delegate
                    {
                        saveCalled = true;
                        return true;
                    });
                    form.ReloadForTest();
                    Assert(saveCalled && !form.HasUnsavedChangesForTest() &&
                        form.PendingChangeCountForTest() == 0,
                        "保存成功后没有继续执行重新读取。");

                    form.SetEditorValuesForTest(999, 7, 70);
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Cancel);
                    Assert(form.SimulateFormClosingForTest(),
                        "取消关闭时窗体没有保留。");
                    form.SetUnsavedDecisionForTest(UnsavedChangesDecision.Discard);
                    Assert(!form.SimulateFormClosingForTest(),
                        "放弃改动后关闭仍被错误阻止。");
                    form.ResetFieldsForTest();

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
                        form.SetStoryValueForTest(riskStoryIndex, 1);
                        form.SetAdvancedVariableForTest(
                            unknownVariableIndex,
                            7);
                        form.Show();
                        Application.DoEvents();

                        string prefix = Path.GetFullPath(args[1]);
                        TabControl tabs = FindTabControl(form);
                        Assert(tabs != null && tabs.TabPages.Count == 7, "标签页数量不正确。");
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
                        form.ResetFieldsForTest();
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
                "-story.png",
                "-diagnostics.png",
                "-advanced.png",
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
