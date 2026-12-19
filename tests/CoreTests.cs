using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using R3Trainer.Core;
using R3Trainer.Rance3;

namespace R3Trainer.Tests
{
    internal static class CoreTests
    {
        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 2 && args[0] == "--real-save")
                {
                    TestRealSave(args[1]);
                    Console.WriteLine("realSaveTests=OK");
                    return 0;
                }

                TestSyntheticWorkflow();
                Console.WriteLine("slotScan=OK");
                Console.WriteLine("fieldRules=OK");
                TestCharacterRules();
                Console.WriteLine("characterRules=OK");
                Console.WriteLine("growthAssistant=OK");
                TestBackupHistory();
                Console.WriteLine("backupHistory=OK");
                TestR3RequiredFieldValidation();
                Console.WriteLine("r3Validation=OK");
                TestDiagnostics();
                Console.WriteLine("diagnostics=OK");
                TestProgress();
                Console.WriteLine("progress=OK");
                TestItemsAndSettings();
                Console.WriteLine("itemsAndSettings=OK");
                TestEquipmentRules();
                Console.WriteLine("equipmentRules=OK");
                TestStoryItems();
                Console.WriteLine("storyItems=OK");
                TestAdvancedVariables();
                Console.WriteLine("advancedVariables=OK");
                TestBatchAtomicity();
                Console.WriteLine("batchAtomicity=OK");
                Console.WriteLine("writerAndRestore=OK");
                Console.WriteLine("externalChangeGuard=OK");
                Console.WriteLine("coreTests=OK");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex.Message);
                return 1;
            }
        }

        private static void TestSyntheticWorkflow()
        {
            string tempRoot = CreateTempRoot("rance3-core-tests-");
            try
            {
                string savePath = Path.Combine(tempRoot, "RANCE3SA.asd");
                byte[] originalBytes = TestFixtures.BuildSystem38Save();
                File.WriteAllBytes(savePath, originalBytes);
                File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3.exe"), new byte[] { 1 });
                File.WriteAllBytes(Path.Combine(tempRoot, "RANCE3SA.ALD"), new byte[] { 2 });
                File.Copy(savePath, Path.Combine(tempRoot, "RANCE3SC.asd"), false);

                Assert(R3Profile.IsGameDirectory(tempRoot), "有效游戏目录识别失败。");
                List<R3SlotInfo> slots = R3Profile.FindSlots(tempRoot);
                Assert(slots.Count == 2, "槽位扫描数量不正确。");
                Assert(slots[0].SlotIndex == 0 && slots[1].SlotIndex == 2, "槽位字母排序不正确。");
                Assert(!ProcessGuard.IsProcessRunning("rance3_trainer_no_such_process"), "进程检测误报。");

                SaveContainer save = SaveContainer.FromBytes(originalBytes);
                R3LoadedValues loaded = R3Profile.Read(save);
                Assert(loaded.Money == 256, "金钱初始值错误。");
                Assert(loaded.HealingHerb == 5, "世色癌初始值错误。");
                Assert(loaded.RanceHp == 70 && loaded.RanceHpMax == 70, "兰斯 HP 初始值错误。");
                Assert(loaded.Characters.Count == 8, "角色数量不正确。");
                Assert(loaded.Characters[0].IsPresent, "兰斯入队标记读取错误。");
                Assert(loaded.Characters[1].IsPresent, "希露应跟随兰斯入队状态。");
                Assert(loaded.Characters[2].IsPresent, "加奈美入队标记读取错误。");
                Assert(!loaded.Characters[3].IsPresent, "志津香入队标记读取错误。");
                Assert(loaded.Characters[3].Level == 35 &&
                    loaded.Characters[3].CalculatedHpMax == 84 &&
                    loaded.Characters[3].CalculatedSpMax == 240,
                    "志津香初始成长值错误。");

                Assert(R3Profile.BuildChanges(loaded, 256, 5, 70).Count == 0, "无改动时产生了变更。");
                ExpectInvalid(delegate { R3Profile.BuildChanges(loaded, 256, 5, 71); }, "HP 超上限");
                ExpectInvalid(delegate { R3Profile.BuildChanges(loaded, 65536, 5, 70); }, "16 位越界");
                ExpectInvalid(delegate { R3Profile.BuildChanges(loaded, 256, -1, 70); }, "负数");

                List<R3FieldChange> warnings = R3Profile.BuildChanges(loaded, 60001, 31, 0);
                Assert(warnings.Count == 3, "警告字段数量不正确。");
                for (int index = 0; index < warnings.Count; index++)
                    Assert(warnings[index].Warning.Length > 0, "边界警告没有生成。");

                List<R3FieldChange> changes = R3Profile.BuildChanges(loaded, 12000, 7, 69);
                Assert(changes.Count == 3, "正常变更数量不正确。");
                SaveContainer proposed = R3Profile.ApplyChanges(originalBytes, changes);
                byte[] candidateBytes = proposed.ToArray();
                int pageOffset = ReadInt32(originalBytes, SaveContainer.VarSysOffset);
                AssertOnlyAllowedBytesChanged(originalBytes, candidateBytes, pageOffset, changes);

                SaveWriteResult writeResult = SaveWriter.Write(proposed, savePath, originalBytes);
                Assert(BytesEqual(File.ReadAllBytes(savePath), candidateBytes), "写盘结果与候选不一致。");
                Assert(BytesEqual(File.ReadAllBytes(writeResult.BackupPath), originalBytes), ".bak 不是原存档。");
                Assert(!File.Exists(savePath + ".tmp"), "写入后残留 .tmp。");

                SaveContainer written = SaveContainer.Load(savePath);
                R3LoadedValues writtenValues = R3Profile.Read(written);
                Assert(writtenValues.Money == 12000, "写后金钱错误。");
                Assert(writtenValues.HealingHerb == 7, "写后世色癌错误。");
                Assert(writtenValues.RanceHp == 69, "写后 HP 错误。");

                byte[] writtenBytes = File.ReadAllBytes(savePath);
                byte[] externalBytes = (byte[])writtenBytes.Clone();
                WriteInt32(externalBytes, SaveContainer.SceneIndexOffset, 999);
                File.WriteAllBytes(savePath, externalBytes);
                SaveContainer staleProposed = SaveContainer.FromBytes(writtenBytes);
                staleProposed.SetValue(0, R3Profile.Money, 13000);
                ExpectInvalid(
                    delegate { SaveWriter.Write(staleProposed, savePath, writtenBytes); },
                    "外部变化覆盖保护");
                Assert(BytesEqual(File.ReadAllBytes(savePath), externalBytes), "拒绝覆盖时修改了文件。");

                SaveWriteResult restoreResult = SaveWriter.RestoreBackup(savePath, externalBytes);
                Assert(BytesEqual(File.ReadAllBytes(savePath), originalBytes), "恢复结果不是原存档。");
                Assert(BytesEqual(File.ReadAllBytes(writeResult.BackupPath), originalBytes), "恢复改坏了 .bak。");
                Assert(File.Exists(restoreResult.PreRestoreBackupPath), "没有保存恢复前状态。");
                Assert(
                    BytesEqual(File.ReadAllBytes(restoreResult.PreRestoreBackupPath), externalBytes),
                    "恢复前备份内容不正确。");
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static void TestCharacterRules()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            SaveContainer save = SaveContainer.FromBytes(bytes);
            R3LoadedValues loaded = R3Profile.Read(save);

            R3CharacterDef rance = R3Profile.GetCharacterDefinition(R3CharacterId.Rance);
            Assert(rance.CalculateUpgradeCost(20) == 400, "兰斯 20 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(21) == 1250, "兰斯 21 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(30) == 1700, "兰斯 30 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(31) == 3300, "兰斯 31 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(40) == 4200, "兰斯 40 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(41) == 8400, "兰斯 41 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(50) == 10200, "兰斯 50 级经验阈值错误。");
            Assert(rance.CalculateUpgradeCost(51) == 15500, "兰斯 51 级经验阈值错误。");

            R3CharacterDef cielle = R3Profile.GetCharacterDefinition(R3CharacterId.Cielle);
            Assert(cielle.CalculateUpgradeCost(10) == 350, "希露 10 级经验阈值错误。");
            Assert(cielle.CalculateUpgradeCost(51) == 15550, "希露 51 级经验阈值错误。");

            R3CharacterValues ranceValues = R3Profile.GetCharacter(loaded, R3CharacterId.Rance);
            R3CharacterDraft source = ranceValues.ToDraft();
            source.Exp = 1000;
            R3CharacterDraft before = source.Clone();
            R3GrowthResult ranceGrowth = R3Profile.ApplyLevelUp(ranceValues, source, 12);
            Assert(ranceGrowth.Changed && ranceGrowth.LevelsGained == 2, "兰斯连续升级结果错误。");
            Assert(ranceGrowth.ExperienceSpent == 610, "兰斯连续升级经验消耗错误。");
            Assert(ranceGrowth.Draft.Level == 12 && ranceGrowth.Draft.Exp == 390,
                "兰斯连续升级后的等级或经验错误。");
            Assert(ranceGrowth.Draft.Hp == 80 && ranceGrowth.Draft.Sp == 102,
                "兰斯新等级 HP/SP 上限错误。");
            Assert(ranceGrowth.Draft.StoredHpMax == 80 && ranceGrowth.Draft.StoredSpMax == 102,
                "兰斯存储显示上限没有同步。");
            AssertDraftEqual(source, before, "升级失败修改了输入草稿");

            List<R3FieldChange> ranceChanges = R3Profile.BuildCharacterChanges(
                ranceValues,
                ranceGrowth.Draft);
            Assert(ranceChanges.Count == 6, "兰斯成长助手联动字段数量错误。");

            R3CharacterDraft manualLevel = ranceValues.ToDraft();
            manualLevel.Level = 11;
            List<R3FieldChange> manualChanges = R3Profile.BuildCharacterChanges(
                ranceValues,
                manualLevel);
            Assert(manualChanges.Count == 1, "直接编辑等级擅自联动了其他字段。");
            Assert(manualChanges[0].VariableIndex == ranceValues.Definition.LevelVariable,
                "直接编辑等级写错了字段。");
            Assert(manualChanges[0].Warning.Length > 0, "手动改等级未提示存储上限不同步。");

            R3CharacterValues cielleValues = R3Profile.GetCharacter(loaded, R3CharacterId.Cielle);
            R3CharacterDraft cielleDraft = cielleValues.ToDraft();
            cielleDraft.Exp = 1000;
            R3GrowthResult cielleGrowth = R3Profile.ApplyLevelUp(cielleValues, cielleDraft, 11);
            Assert(cielleGrowth.Draft.Level == 11 && cielleGrowth.Draft.Exp == 650,
                "希露升级结果错误。");
            Assert(cielleGrowth.Draft.Hp == 36 && cielleGrowth.Draft.Sp == 96,
                "希露升级 HP/SP 错误。");
            Assert(cielleGrowth.Draft.StoredHpMax == 36 && cielleGrowth.Draft.StoredSpMax == 96,
                "希露存储显示上限没有同步。");

            R3CharacterDraft insufficient = ranceValues.ToDraft();
            insufficient.Exp = 300;
            R3CharacterDraft insufficientBefore = insufficient.Clone();
            ExpectInvalid(
                delegate { R3Profile.ApplyLevelUp(ranceValues, insufficient, 12); },
                "第一级足够但第二级经验不足的升级");
            AssertDraftEqual(insufficient, insufficientBefore, "经验不足时修改了草稿");

            R3CharacterDraft fillDraft = ranceValues.ToDraft();
            R3GrowthResult fill = R3Profile.FillNextLevelExperience(ranceValues, fillDraft);
            Assert(fill.Changed && fill.Draft.Exp == 300, "补足下一级经验结果错误。");
            R3GrowthResult fillAgain = R3Profile.FillNextLevelExperience(ranceValues, fill.Draft);
            Assert(!fillAgain.Changed && fillAgain.Draft.Exp == 300,
                "经验已足够时补足操作不应降低经验。");

            R3CharacterValues shizuka = R3Profile.GetCharacter(loaded, R3CharacterId.Shizuka);
            ExpectInvalid(
                delegate { R3Profile.ApplyLevelUp(shizuka, shizuka.ToDraft(), 36); },
                "未入队角色使用升级助手");
            ExpectInvalid(
                delegate { R3Profile.FillNextLevelExperience(shizuka, shizuka.ToDraft()); },
                "未入队角色补足经验");

            TestTalentLimits();
            TestMaximumRepresentableLevel(loaded);
        }

        private static void TestTalentLimits()
        {
            R3CharacterId[] cappedCharacters =
            {
                R3CharacterId.Kanami,
                R3CharacterId.Shizuka,
                R3CharacterId.Sel,
                R3CharacterId.Lia,
                R3CharacterId.Maris,
                R3CharacterId.Mili
            };

            for (int index = 0; index < cappedCharacters.Length; index++)
            {
                R3CharacterId id = cappedCharacters[index];
                R3CharacterDef definition = R3Profile.GetCharacterDefinition(id);
                int limit = definition.TalentLevelLimit;
                int previousLevel = limit - 1;
                byte[] bytes = TestFixtures.BuildSystem38Save();
                int pageOffset = ReadInt32(bytes, SaveContainer.VarSysOffset);
                TestFixtures.SetValue(bytes, pageOffset, definition.PresenceVariable, 1);
                TestFixtures.SetValue(bytes, pageOffset, definition.LevelVariable, previousLevel);
                TestFixtures.SetValue(bytes, pageOffset, definition.HpVariable, (int)definition.CalculateHpMax(previousLevel));
                TestFixtures.SetValue(bytes, pageOffset, definition.SpVariable, (int)definition.CalculateSpMax(previousLevel));
                TestFixtures.SetValue(bytes, pageOffset, definition.ExpVariable, 65535);

                R3LoadedValues loaded = R3Profile.Read(SaveContainer.FromBytes(bytes));
                R3CharacterValues values = R3Profile.GetCharacter(loaded, id);
                R3CharacterDraft draft = values.ToDraft();
                R3GrowthResult result = R3Profile.ApplyLevelUp(values, draft, limit);
                Assert(result.Draft.Level == limit, definition.Name + " 没有升到才能限界。");
                ExpectInvalid(
                    delegate { R3Profile.ApplyLevelUp(values, draft, limit + 1); },
                    definition.Name + " 超过才能限界");
                ExpectInvalid(
                    delegate { R3Profile.FillNextLevelExperience(values, result.Draft); },
                    definition.Name + " 在才能限界补足经验");
            }
        }

        private static void TestMaximumRepresentableLevel(R3LoadedValues loaded)
        {
            R3CharacterValues rance = R3Profile.GetCharacter(loaded, R3CharacterId.Rance);
            R3CharacterDraft draft = rance.ToDraft();
            draft.Exp = 65535;
            ExpectInvalid(
                delegate
                {
                    R3Profile.ApplyLevelUp(
                        rance,
                        draft,
                        rance.Definition.MaximumGrowthLevel + 1);
                },
                "升级到超过 16 位公式存储范围的等级");

            R3CharacterDraft ranceDraft = rance.ToDraft();
            ranceDraft.Level = 20000;
            List<R3FieldChange> changes = R3Profile.BuildCharacterChanges(rance, ranceDraft);
            Assert(changes.Count > 0 && changes[0].Warning.Length > 0,
                "手动等级超过公式存储范围时没有提示。");
        }

        private static void TestBackupHistory()
        {
            string tempRoot = CreateTempRoot("rance3-history-tests-");
            try
            {
                string savePath = Path.Combine(tempRoot, "RANCE3SA.asd");
                byte[] originalBytes = TestFixtures.BuildSystem38Save();
                File.WriteAllBytes(savePath, originalBytes);

                BackupEntry originalEntry = BackupHistory.CreateSnapshot(
                    savePath,
                    SnapshotKind.Manual,
                    "first\nnote\t");
                Assert(originalEntry.Kind == SnapshotKind.Original,
                    "首次快照没有强制标记为原始。");
                Assert(originalEntry.Note == "first note",
                    "快照备注没有清理换行或制表符。");
                Assert(BytesEqual(File.ReadAllBytes(originalEntry.FilePath), originalBytes),
                    "原始快照没有保存最初存档。");
                Assert(BackupHistory.GetBackupDirectory(savePath).StartsWith(
                    Path.GetFullPath(tempRoot),
                    StringComparison.OrdinalIgnoreCase),
                    "快照目录越出了存档目录。");

                byte[] bytes300 = (byte[])originalBytes.Clone();
                int pageOffset = ReadInt32(bytes300, SaveContainer.VarSysOffset);
                TestFixtures.SetValue(bytes300, pageOffset, R3Profile.Money, 300);
                File.WriteAllBytes(savePath, bytes300);
                BackupEntry auto300 = BackupHistory.CreateSnapshot(
                    savePath,
                    SnapshotKind.Original,
                    "auto 300");
                Assert(auto300.Kind == SnapshotKind.Auto,
                    "已有原始快照后仍创建了第二个原始快照。");
                Assert(BytesEqual(File.ReadAllBytes(auto300.FilePath), bytes300),
                    "自动快照内容不正确。");

                byte[] bytes400 = (byte[])bytes300.Clone();
                TestFixtures.SetValue(bytes400, pageOffset, R3Profile.Money, 400);
                File.WriteAllBytes(savePath, bytes400);
                RestoreSnapshotResult restored = BackupHistory.RestoreSnapshot(
                    savePath,
                    auto300.FilePath,
                    bytes400);
                Assert(restored.Changed, "快照恢复没有报告改动。");
                Assert(restored.BeforeRestoreSnapshot != null &&
                    restored.BeforeRestoreSnapshot.Kind == SnapshotKind.Auto,
                    "恢复前没有创建自动快照。");
                Assert(BytesEqual(
                    File.ReadAllBytes(restored.BeforeRestoreSnapshot.FilePath),
                    bytes400),
                    "恢复前快照没有保存当前状态。");
                Assert(BytesEqual(File.ReadAllBytes(savePath), bytes300),
                    "恢复后的存档与所选快照不一致。");
                Assert(BytesEqual(File.ReadAllBytes(savePath + ".bak"), bytes400),
                    "快照恢复没有保留 .bak。");

                Assert(
                    BackupHistory.IsCurrentSaveEqualToSnapshot(
                        savePath,
                        auto300.FilePath),
                    "相同磁盘存档与快照未识别为一致。");
                byte[] changedCurrent = (byte[])bytes300.Clone();
                TestFixtures.SetValue(
                    changedCurrent,
                    pageOffset,
                    R3Profile.Money,
                    401);
                File.WriteAllBytes(savePath, changedCurrent);
                Assert(
                    !BackupHistory.IsCurrentSaveEqualToSnapshot(
                        savePath,
                        auto300.FilePath),
                    "当前磁盘存档变化后仍误判为与快照一致。");
                File.WriteAllBytes(savePath, bytes300);

                int countBeforeNoOp = BackupHistory.List(savePath).Count;
                RestoreSnapshotResult noOp = BackupHistory.RestoreSnapshot(
                    savePath,
                    auto300.FilePath,
                    File.ReadAllBytes(savePath));
                Assert(!noOp.Changed && noOp.BeforeRestoreSnapshot == null,
                    "恢复相同内容时不应创建额外快照。");
                Assert(BackupHistory.List(savePath).Count == countBeforeNoOp,
                    "无改动恢复改变了历史数量。");

                BackupEntry autoNoteEntry = BackupHistory.List(savePath)
                    .Find(delegate(BackupEntry entry)
                    {
                        return String.Equals(
                            entry.FilePath,
                            auto300.FilePath,
                            StringComparison.OrdinalIgnoreCase);
                    });
                Assert(autoNoteEntry != null, "备注测试找不到目标快照。");
                string longNote = "a\r\nb\tc" + new string('x', 200);
                BackupHistory.SaveNote(auto300.FilePath, longNote);
                BackupEntry noted = BackupHistory.List(savePath)
                    .Find(delegate(BackupEntry entry)
                    {
                        return String.Equals(
                            entry.FilePath,
                            auto300.FilePath,
                            StringComparison.OrdinalIgnoreCase);
                    });
                Assert(noted.Note.Length == BackupHistory.MaxNoteLength,
                    "快照备注没有截断到上限。");
                Assert(noted.Note.IndexOf('\r') < 0 &&
                    noted.Note.IndexOf('\n') < 0 &&
                    noted.Note.IndexOf('\t') < 0,
                    "快照备注没有单行化。");
                byte[] noteBytes = File.ReadAllBytes(auto300.FilePath + ".note.txt");
                Assert(noteBytes.Length < 3 ||
                    noteBytes[0] != 0xef ||
                    noteBytes[1] != 0xbb ||
                    noteBytes[2] != 0xbf,
                    "快照备注写入了 UTF-8 BOM。");
                BackupHistory.SaveNote(auto300.FilePath, String.Empty);
                Assert(!File.Exists(auto300.FilePath + ".note.txt"),
                    "空备注没有删除旧备注文件。");

                byte[] staleExpected = (byte[])File.ReadAllBytes(savePath).Clone();
                staleExpected[0] ^= 0xff;
                ExpectInvalid(
                    delegate
                    {
                        BackupHistory.RestoreSnapshot(
                            savePath,
                            auto300.FilePath,
                            staleExpected);
                    },
                    "快照恢复外部变化保护");
                Assert(BytesEqual(File.ReadAllBytes(savePath), bytes300),
                    "外部变化保护失败后仍修改了存档。");

                byte[] currentBytes = File.ReadAllBytes(savePath);
                for (int index = 0; index < 25; index++)
                {
                    BackupHistory.CreateSnapshot(
                        savePath,
                        SnapshotKind.Auto,
                        "auto-" + index.ToString());
                }
                for (int index = 0; index < 23; index++)
                {
                    BackupHistory.CreateSnapshot(
                        savePath,
                        SnapshotKind.Manual,
                        "manual-" + index.ToString());
                }

                List<BackupEntry> entries = BackupHistory.List(savePath);
                int autoCount = 0;
                int manualCount = 0;
                int originalCount = 0;
                for (int index = 0; index < entries.Count; index++)
                {
                    if (entries[index].Kind == SnapshotKind.Auto)
                        autoCount++;
                    else if (entries[index].Kind == SnapshotKind.Manual)
                        manualCount++;
                    else
                        originalCount++;
                }
                Assert(originalCount == 1, "原始快照没有永久保留且唯一。");
                Assert(autoCount == BackupHistory.MaxAutoSnapshots,
                    "自动快照没有裁剪到最近 20 份。");
                Assert(manualCount == BackupHistory.MaxManualSnapshots,
                    "手动快照没有裁剪到最近 20 份。");
                Assert(File.Exists(originalEntry.FilePath) &&
                    BytesEqual(File.ReadAllBytes(originalEntry.FilePath), originalBytes),
                    "裁剪历史时修改或删除了原始快照。");
                Assert(BytesEqual(File.ReadAllBytes(savePath), currentBytes),
                    "创建和裁剪快照不应修改当前存档。");

                string invalidSnapshot = Path.Combine(
                    BackupHistory.GetBackupDirectory(savePath),
                    "manual-29990101-000000-000.asd");
                File.WriteAllBytes(invalidSnapshot, new byte[] { 1, 2, 3 });
                ExpectInvalid(
                    delegate
                    {
                        BackupHistory.RestoreSnapshot(
                            savePath,
                            invalidSnapshot,
                            currentBytes);
                    },
                    "损坏快照恢复");
                Assert(BytesEqual(File.ReadAllBytes(savePath), currentBytes),
                    "损坏快照拒绝后修改了当前存档。");
                ExpectInvalid(
                    delegate
                    {
                        BackupHistory.RestoreSnapshot(
                            savePath,
                            Path.Combine(tempRoot, "outside.asd"),
                            currentBytes);
                    },
                    "历史目录之外的文件恢复");
                string corruptSource = Path.Combine(tempRoot, "RANCE3SZ.asd");
                File.WriteAllBytes(corruptSource, new byte[] { 1, 2, 3 });
                ExpectInvalid(
                    delegate
                    {
                        BackupHistory.CreateSnapshot(
                            corruptSource,
                            SnapshotKind.Auto,
                            "bad source");
                    },
                    "损坏源存档创建快照");
                Assert(!Directory.Exists(BackupHistory.GetBackupDirectory(corruptSource)),
                    "损坏源存档不应建立历史目录。");
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static byte[] BuildR3IncompleteSave()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            int pageOffset = ReadInt32(bytes, SaveContainer.VarSysOffset);
            WriteInt32(bytes, pageOffset, 20);
            return bytes;
        }

        private static BackupEntry FindBackupEntry(
            List<BackupEntry> entries,
            string path)
        {
            for (int index = 0; index < entries.Count; index++)
            {
                if (String.Equals(
                    entries[index].FilePath,
                    path,
                    StringComparison.OrdinalIgnoreCase))
                    return entries[index];
            }
            return null;
        }

        private static void TestR3RequiredFieldValidation()
        {
            string tempRoot = CreateTempRoot("rance3-validation-tests-");
            try
            {
                string savePath = Path.Combine(tempRoot, "RANCE3SA.asd");
                byte[] valid = TestFixtures.BuildSystem38Save();
                byte[] incomplete = BuildR3IncompleteSave();
                File.WriteAllBytes(savePath, valid);

                SaveContainer container = SaveContainer.FromBytes(incomplete);
                SavePageInfo page;
                Assert(container.TryGetPage(0, out page) && page.ValueCount == 10,
                    "缺少 R3 字段的夹具应先通过容器结构解析。");
                ExpectInvalidData(
                    delegate { R3Profile.Read(container); },
                    "第 0 页缺少 R3 必需字段");

                string incompletePath = Path.Combine(tempRoot, "RANCE3SZ.asd");
                File.WriteAllBytes(incompletePath, incomplete);
                ExpectInvalidData(
                    delegate { SaveWriter.Write(container, incompletePath, incomplete); },
                    "写入缺少 R3 必需字段的候选存档");
                Assert(BytesEqual(File.ReadAllBytes(incompletePath), incomplete) &&
                    !File.Exists(incompletePath + ".tmp") &&
                    !File.Exists(incompletePath + ".bak"),
                    "缺少 R3 必需字段时不应写入或生成备份。");

                File.WriteAllBytes(savePath + ".bak", incomplete);
                ExpectInvalidData(
                    delegate { SaveWriter.ValidateBackupFile(savePath); },
                    ".bak 预检缺少 R3 必需字段");
                ExpectInvalidData(
                    delegate { SaveWriter.RestoreBackup(savePath, valid); },
                    ".bak 恢复缺少 R3 必需字段");
                Assert(BytesEqual(File.ReadAllBytes(savePath), valid) &&
                    !File.Exists(savePath + ".before-restore.bak"),
                    "拒绝缺少 R3 字段的 .bak 时不应改动当前存档或生成恢复前备份。");

                string backupDirectory = BackupHistory.GetBackupDirectory(savePath);
                Directory.CreateDirectory(backupDirectory);
                string badContainer = Path.Combine(
                    backupDirectory,
                    "auto-29990101-000000-001.asd");
                string incompleteSnapshot = Path.Combine(
                    backupDirectory,
                    "manual-29990101-000000-002.asd");
                string invalidOriginal = Path.Combine(
                    backupDirectory,
                    "original-29990101-000000-003.asd");
                File.WriteAllBytes(badContainer, new byte[] { 1, 2, 3 });
                File.WriteAllBytes(incompleteSnapshot, incomplete);
                File.WriteAllBytes(invalidOriginal, incomplete);

                List<BackupEntry> entries = BackupHistory.List(savePath);
                BackupEntry badContainerEntry = FindBackupEntry(entries, badContainer);
                BackupEntry incompleteEntry = FindBackupEntry(entries, incompleteSnapshot);
                BackupEntry invalidOriginalEntry = FindBackupEntry(entries, invalidOriginal);
                Assert(badContainerEntry != null && !badContainerEntry.IsValid &&
                    !String.IsNullOrEmpty(badContainerEntry.ValidationError),
                    "历史列表没有标记容器损坏的快照。");
                Assert(incompleteEntry != null && !incompleteEntry.IsValid &&
                    !String.IsNullOrEmpty(incompleteEntry.ValidationError),
                    "历史列表没有标记缺少 R3 必需字段的快照。");
                Assert(invalidOriginalEntry != null && !invalidOriginalEntry.IsValid,
                    "无效原始快照没有被标记为损坏。");

                ExpectInvalidData(
                    delegate
                    {
                        BackupHistory.SaveNote(
                            incompleteSnapshot,
                            "不应写入");
                    },
                    "给损坏快照写备注");
                Assert(!File.Exists(incompleteSnapshot + ".note.txt"),
                    "损坏快照仍被写入了备注文件。");

                int countBeforeRestore = entries.Count;
                ExpectInvalidData(
                    delegate
                    {
                        BackupHistory.RestoreSnapshot(
                            savePath,
                            incompleteSnapshot,
                            valid);
                    },
                    "恢复缺少 R3 必需字段的快照");
                Assert(BytesEqual(File.ReadAllBytes(savePath), valid) &&
                    BackupHistory.List(savePath).Count == countBeforeRestore,
                    "拒绝无效快照后修改了存档或新增了恢复前快照。");

                BackupEntry created = BackupHistory.CreateSnapshot(
                    savePath,
                    SnapshotKind.Manual,
                    "有效原始快照");
                Assert(created.Kind == SnapshotKind.Original && created.IsValid,
                    "损坏的原始快照不应阻止创建新的有效原始快照。");

                string incompleteSource = Path.Combine(tempRoot, "RANCE3SY.asd");
                File.WriteAllBytes(incompleteSource, incomplete);
                ExpectInvalidData(
                    delegate
                    {
                        BackupHistory.CreateSnapshot(
                            incompleteSource,
                            SnapshotKind.Auto,
                            "无效来源");
                    },
                    "从缺少 R3 必需字段的存档创建快照");
                Assert(!Directory.Exists(
                    BackupHistory.GetBackupDirectory(incompleteSource)),
                    "缺少 R3 必需字段的源存档不应创建历史目录。");
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static void TestDiagnostics()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            R3LoadedValues loaded = R3Profile.Read(SaveContainer.FromBytes(bytes));

            List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(loaded);
            R3DiagnosticResult clean = R3Diagnostics.Analyze(loaded, drafts);
            Assert(clean.Issues.Count == 0, "合规草稿产生了误报。");

            drafts[0].Exp = 65535;
            Assert(R3Diagnostics.Analyze(loaded, drafts).Issues.Count == 0,
                "经验余数被错误地当成等级不匹配。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Hp = 71;
            R3CharacterDraft hpBefore = drafts[0].Clone();
            R3DiagnosticResult hpIssues = R3Diagnostics.Analyze(loaded, drafts);
            Assert(hpIssues.Issues.Count == 1 &&
                hpIssues.Issues[0].Code == R3DiagnosticCode.HpAboveMaximum &&
                hpIssues.Issues[0].CanAutoFix,
                "HP 超过派生上限没有生成可修复问题。");
            R3RepairResult hpRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(hpRepair.Changed && hpRepair.RepairedCount == 1 &&
                hpRepair.Drafts[0].Hp == 70,
                "HP 超限没有修复到派生上限。");
            AssertDraftEqual(drafts[0], hpBefore, "体检修复修改了输入草稿。");
            R3Profile.BuildCharacterChanges(loaded.Characters[0], hpRepair.Drafts[0]);

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Sp = 91;
            R3RepairResult spRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(spRepair.Drafts[0].Sp == 90 && drafts[0].Sp == 91,
                "SP 超限修复结果或输入隔离错误。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Level = 15;
            R3DiagnosticResult storedIssues = R3Diagnostics.Analyze(loaded, drafts);
            Assert(storedIssues.Issues.Count == 2 &&
                storedIssues.AutoFixableCount == 2,
                "兰斯存储显示上限不一致没有生成两个可修复问题。");
            R3CharacterDraft storedBefore = drafts[0].Clone();
            R3RepairResult storedRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(storedRepair.Drafts[0].StoredHpMax == 95 &&
                storedRepair.Drafts[0].StoredSpMax == 120,
                "存储显示上限没有同步到等级派生值。");
            AssertDraftEqual(drafts[0], storedBefore, "显示上限修复修改了输入草稿。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[(int)R3CharacterId.Cielle].Level = 15;
            drafts[(int)R3CharacterId.Cielle].Hp = 44;
            drafts[(int)R3CharacterId.Cielle].Sp = 120;
            R3DiagnosticResult cielleIssues = R3Diagnostics.Analyze(loaded, drafts);
            Assert(cielleIssues.Issues.Count == 2 &&
                cielleIssues.AutoFixableCount == 2,
                "希露存储显示上限不一致没有生成两个可修复问题。");
            R3RepairResult cielleRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(cielleRepair.Drafts[(int)R3CharacterId.Cielle].StoredHpMax == 44 &&
                cielleRepair.Drafts[(int)R3CharacterId.Cielle].StoredSpMax == 120,
                "希露显示上限没有同步到等级派生值。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[(int)R3CharacterId.Kanami].Level = 43;
            drafts[(int)R3CharacterId.Kanami].Hp = 149;
            drafts[(int)R3CharacterId.Kanami].Sp = 695;
            R3DiagnosticResult talentIssues = R3Diagnostics.Analyze(loaded, drafts);
            R3DiagnosticIssue talentIssue = FindIssue(
                talentIssues,
                R3DiagnosticCode.LevelAboveTalentLimit);
            Assert(talentIssue != null && !talentIssue.CanAutoFix,
                "超过才能限界没有列为人工确认。");
            R3RepairResult noAutoRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(!noAutoRepair.Changed && noAutoRepair.Drafts[(int)R3CharacterId.Kanami].Level == 43,
                "人工确认项被自动修复。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Level = 9;
            drafts[0].Hp = 60;
            drafts[0].Sp = 80;
            drafts[0].StoredHpMax = 65;
            drafts[0].StoredSpMax = 84;
            R3DiagnosticResult lowLevelIssues = R3Diagnostics.Analyze(loaded, drafts);
            R3DiagnosticIssue lowLevelIssue = FindIssue(
                lowLevelIssues,
                R3DiagnosticCode.LevelBelowInitial);
            Assert(lowLevelIssue != null && !lowLevelIssue.CanAutoFix &&
                lowLevelIssues.Issues.Count == 1,
                "低于初始等级没有仅列为人工确认。");
            R3RepairResult lowLevelRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(!lowLevelRepair.Changed && lowLevelRepair.Drafts[0].Level == 9,
                "低于初始等级被程序擅自改写。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Level = 20000;
            drafts[0].Hp = 70;
            drafts[0].Sp = 90;
            R3DiagnosticResult overflowIssues = R3Diagnostics.Analyze(loaded, drafts);
            Assert(FindIssue(
                overflowIssues,
                R3DiagnosticCode.DerivedMaximumBeyondStorage) != null &&
                overflowIssues.AutoFixableCount == 0,
                "超过 16 位派生上限没有要求人工确认。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].Hp = 71;
            drafts[(int)R3CharacterId.Kanami].Level = 70000;
            R3CharacterDraft ranceBefore = drafts[0].Clone();
            R3CharacterDraft kanamiBefore = drafts[(int)R3CharacterId.Kanami].Clone();
            ExpectInvalid(
                delegate { R3Diagnostics.Repair(loaded, drafts); },
                "体检批量修复中一个草稿非法");
            AssertDraftEqual(drafts[0], ranceBefore, "批量修复失败后兰斯草稿出现部分修改。");
            AssertDraftEqual(
                drafts[(int)R3CharacterId.Kanami],
                kanamiBefore,
                "批量修复失败后加奈美草稿出现部分修改。");
        }

        private static R3DiagnosticIssue FindIssue(
            R3DiagnosticResult result,
            R3DiagnosticCode code)
        {
            for (int index = 0; index < result.Issues.Count; index++)
            {
                if (result.Issues[index].Code == code)
                    return result.Issues[index];
            }
            return null;
        }

        private static R3FieldChange FindChangeByVariable(
            IList<R3FieldChange> changes,
            int variableIndex)
        {
            for (int index = 0; index < changes.Count; index++)
            {
                if (changes[index].VariableIndex == variableIndex)
                    return changes[index];
            }
            return null;
        }

        private static void TestProgress()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            int pageOffset = ReadInt32(bytes, SaveContainer.VarSysOffset);
            TestFixtures.SetValue(bytes, pageOffset, R3Progress.MapVariable, 7);
            TestFixtures.SetValue(bytes, pageOffset, R3Progress.StageVariable, 4);

            R3ProgressInfo progress = R3Progress.Read(SaveContainer.FromBytes(bytes));
            Assert(progress.StageValue == 4 && progress.MapValue == 7,
                "基础进度变量读取错误。");
            Assert(progress.ScenePage == 5 && progress.SceneIndex == 517,
                "当前场景索引读取错误。");
            Assert(progress.StageLabel == "阶段 4（脚本门控值 1–4）",
                "已知阶段标签错误。");
            Assert(R3Profile.GetKnownLabel(R3Progress.StageVariable).IndexOf("只读") >= 0 &&
                R3Profile.GetKnownLabel(R3Progress.MapVariable).IndexOf("只读") >= 0,
                "基础进度字段没有标明只读。");

            TestFixtures.SetValue(bytes, pageOffset, R3Progress.StageVariable, 99);
            progress = R3Progress.Read(SaveContainer.FromBytes(bytes));
            Assert(progress.StageValue == 99 &&
                progress.StageLabel.IndexOf("未确认") >= 0,
                "未知阶段值被错误地当作已知章节。");
        }

        private static void TestItemsAndSettings()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            R3LoadedValues loaded = R3Profile.Read(SaveContainer.FromBytes(bytes));
            Assert(loaded.Items.Count == 12, "物品目录数量不正确。");
            Assert(loaded.Settings.Count == 5, "设置目录数量不正确。");
            Assert(loaded.HealingHerb == 5, "世色癌初始值错误。");
            int bulkQuantityCount = 0;
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                if (R3ItemCatalog.Items[index].SupportsBulkQuantity)
                    bulkQuantityCount++;
            }
            Assert(
                bulkQuantityCount == 8 &&
                !R3ItemCatalog.FindByVariable(263).SupportsBulkQuantity &&
                !R3ItemCatalog.FindByVariable(217).SupportsBulkQuantity &&
                !R3ItemCatalog.FindByVariable(257).SupportsBulkQuantity &&
                !R3ItemCatalog.FindByVariable(258).SupportsBulkQuantity,
                "常用页批量数量分类不正确。");

            List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(loaded);
            List<int> items = new List<int>(loaded.Items);
            items[1] = 31;
            items[5] = 2;
            items[11] = 1;
            List<int> settings = new List<int>(loaded.Settings);
            settings[0] = 4;
            settings[2] = 99;
            settings[3] = 1;

            List<R3FieldChange> changes = R3Profile.BuildAllChanges(
                loaded,
                loaded.Money,
                items,
                settings,
                drafts);
            Assert(changes.Count == 6, "物品与设置变更计数错误。");

            R3FieldChange itemChange = FindChangeByVariable(changes, 261);
            Assert(itemChange != null &&
                itemChange.Field == R3FieldId.Consumable &&
                itemChange.Warning.Length > 0,
                "世色癌２超过商店阈值没有生成警告。");
            R3FieldChange booleanItem = FindChangeByVariable(changes, 263);
            Assert(booleanItem != null && booleanItem.Warning.Length > 0,
                "超钢铁饮料非 0/1 值没有生成警告。");
            R3FieldChange levelDew = FindChangeByVariable(changes, 258);
            Assert(levelDew != null && levelDew.Warning.Length > 0,
                "等级露水没有生成独立机制警告。");
            R3FieldChange speed = FindChangeByVariable(changes, 31);
            Assert(speed != null &&
                speed.Field == R3FieldId.Setting &&
                speed.Name.IndexOf("原版营地设置") >= 0 &&
                speed.Warning.Length == 0,
                "原版移动速度设置缺少来源标注或误报。");
            R3FieldChange cheat = FindChangeByVariable(changes, 544);
            Assert(cheat != null &&
                cheat.Name.IndexOf("目标汉化版内置菜单") >= 0,
                "汉化版作弊菜单没有标明来源版本。");
            R3FieldChange rawSetting = FindChangeByVariable(changes, 543);
            Assert(rawSetting != null &&
                rawSetting.NewValue == 99 &&
                rawSetting.Warning.Length > 0,
                "非标准设置原值没有被保留并警告。");

            SaveContainer proposed = R3Profile.ApplyChanges(bytes, changes);
            R3LoadedValues written = R3Profile.Read(proposed);
            Assert(written.Items[1] == 31 &&
                written.Items[5] == 2 &&
                written.Items[11] == 1,
                "物品写入结果错误。");
            Assert(written.Settings[0] == 4 &&
                written.Settings[2] == 99 &&
                written.Settings[3] == 1,
                "设置写入结果错误。");

            ExpectInvalid(
                delegate
                {
                    List<int> invalidItems = new List<int>(loaded.Items);
                    invalidItems[0] = 65536;
                    R3Profile.BuildAllChanges(
                        loaded, loaded.Money, invalidItems, settings, drafts);
                },
                "物品数值越界");
            ExpectInvalid(
                delegate
                {
                    List<int> invalidSettings = new List<int>(loaded.Settings);
                    invalidSettings[0] = -1;
                    R3Profile.BuildAllChanges(
                        loaded, loaded.Money, items, invalidSettings, drafts);
                },
                "设置数值越界");
        }

        private static void TestEquipmentRules()
        {
            int weaponCount = 0;
            int armorCount = 0;
            for (int index = 0; index < R3EquipmentCatalog.Catalogs.Count; index++)
            {
                R3CharacterEquipmentCatalog catalog = R3EquipmentCatalog.Catalogs[index];
                weaponCount += catalog.Weapons.Count;
                armorCount += catalog.Armors.Count;
            }
            Assert(weaponCount == 30 && armorCount == 16,
                "已核实装备目录数量不正确。");

            byte[] bytes = TestFixtures.BuildSystem38Save();
            R3LoadedValues loaded = R3Profile.Read(SaveContainer.FromBytes(bytes));
            R3CharacterValues rance = loaded.Characters[(int)R3CharacterId.Rance];
            R3CharacterDraft weaponDraft = rance.ToDraft();
            weaponDraft.WeaponId = 4;
            weaponDraft.WeaponPower = 22;
            weaponDraft.WeaponSpCost = 8;
            List<R3FieldChange> weaponChanges =
                R3Profile.BuildCharacterChanges(rance, weaponDraft);
            Assert(weaponChanges.Count == 3, "兰斯武器联动字段数量错误。");
            Assert(weaponChanges[0].Field == R3FieldId.CharacterWeapon &&
                weaponChanges[1].Field == R3FieldId.CharacterWeaponPower &&
                weaponChanges[2].Field == R3FieldId.CharacterWeaponSpCost,
                "兰斯武器联动字段或顺序错误。");
            SaveContainer afterWeapon = R3Profile.ApplyChanges(bytes, weaponChanges);
            R3LoadedValues readWeapon = R3Profile.Read(afterWeapon);
            Assert(readWeapon.Characters[(int)R3CharacterId.Rance].WeaponId == 4 &&
                readWeapon.Characters[(int)R3CharacterId.Rance].WeaponPower == 22 &&
                readWeapon.Characters[(int)R3CharacterId.Rance].WeaponSpCost == 8,
                "兰斯武器联动写入结果错误。");

            R3CharacterDraft armorDraft = rance.ToDraft();
            armorDraft.ArmorId = 3;
            armorDraft.ArmorDefense = 10;
            List<R3FieldChange> armorChanges =
                R3Profile.BuildCharacterChanges(rance, armorDraft);
            Assert(armorChanges.Count == 2 &&
                armorChanges[0].Field == R3FieldId.CharacterArmor &&
                armorChanges[1].Field == R3FieldId.CharacterArmorDefense,
                "兰斯防具联动字段错误。");

            R3CharacterDraft unknownDraft = rance.ToDraft();
            unknownDraft.WeaponId = 99;
            List<R3FieldChange> unknownChanges =
                R3Profile.BuildCharacterChanges(rance, unknownDraft);
            Assert(unknownChanges.Count == 1 &&
                unknownChanges[0].Warning.Length > 0,
                "未知武器编号没有保留并警告。");
            R3LoadedValues unknownWritten = R3Profile.Read(
                R3Profile.ApplyChanges(bytes, unknownChanges));
            Assert(unknownWritten.Characters[0].WeaponId == 99,
                "未知武器编号被自动改写。");

            List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].WeaponId = 2;
            drafts[0].WeaponPower = 5;
            drafts[0].WeaponSpCost = 10;
            R3DiagnosticResult mismatch = R3Diagnostics.Analyze(loaded, drafts);
            R3DiagnosticIssue powerIssue = FindIssue(
                mismatch, R3DiagnosticCode.WeaponPowerMismatch);
            R3DiagnosticIssue spIssue = FindIssue(
                mismatch, R3DiagnosticCode.WeaponSpCostMismatch);
            Assert(powerIssue != null && powerIssue.CanAutoFix &&
                spIssue != null && spIssue.CanAutoFix,
                "武器联动值不一致没有生成可修复问题。");
            R3RepairResult mismatchRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(mismatchRepair.Changed &&
                mismatchRepair.Drafts[0].WeaponPower == 9 &&
                mismatchRepair.Drafts[0].WeaponSpCost == 12,
                "武器联动值没有修复到规则值。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].WeaponId = 99;
            drafts[0].ArmorId = 98;
            R3DiagnosticResult unknownGear = R3Diagnostics.Analyze(loaded, drafts);
            R3DiagnosticIssue unknownWeapon = FindIssue(
                unknownGear, R3DiagnosticCode.UnknownWeapon);
            R3DiagnosticIssue unknownArmor = FindIssue(
                unknownGear, R3DiagnosticCode.UnknownArmor);
            Assert(unknownWeapon != null && !unknownWeapon.CanAutoFix &&
                unknownArmor != null && !unknownArmor.CanAutoFix,
                "未知装备编号没有列为人工确认。");
            R3RepairResult unknownRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(!unknownRepair.Changed &&
                unknownRepair.Drafts[0].WeaponId == 99 &&
                unknownRepair.Drafts[0].ArmorId == 98,
                "未知装备编号被体检自动改写。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[0].WeaponId = 8;
            drafts[0].WeaponPower = 200;
            drafts[0].WeaponSpCost = 20;
            drafts[0].ArmorId = 6;
            drafts[0].ArmorDefense = 50;
            R3DiagnosticResult story = R3Diagnostics.Analyze(loaded, drafts);
            int storyCount = 0;
            for (int index = 0; index < story.Issues.Count; index++)
            {
                if (story.Issues[index].Code ==
                    R3DiagnosticCode.StorySensitiveEquipment)
                    storyCount++;
            }
            Assert(storyCount == 2 && story.AutoFixableCount == 0,
                "后期剧情装备没有列为人工确认。");

            byte[] shieldBytes = TestFixtures.BuildSystem38Save();
            int pageOffset = ReadInt32(shieldBytes, SaveContainer.VarSysOffset);
            TestFixtures.SetValue(
                shieldBytes,
                pageOffset,
                R3Profile.GetCharacterDefinition(R3CharacterId.Rance).ShieldVariable,
                99);
            R3LoadedValues shieldLoaded = R3Profile.Read(
                SaveContainer.FromBytes(shieldBytes));
            R3DiagnosticResult shieldIssues = R3Diagnostics.Analyze(
                shieldLoaded,
                R3Profile.CreateOriginalDrafts(shieldLoaded));
            R3DiagnosticIssue shieldIssue = FindIssue(
                shieldIssues, R3DiagnosticCode.UnknownShield);
            Assert(shieldIssue != null && !shieldIssue.CanAutoFix,
                "未知盾牌编号没有列为只读人工确认。");

            drafts = R3Profile.CreateOriginalDrafts(loaded);
            R3CharacterId liaId = R3CharacterId.Lia;
            drafts[(int)liaId].WeaponId = 2;
            drafts[(int)liaId].WeaponPower = 100;
            drafts[(int)liaId].WeaponSpCost = 5;
            List<R3FieldChange> liaChanges = R3Profile.BuildCharacterChanges(
                loaded.Characters[(int)liaId],
                drafts[(int)liaId]);
            Assert(liaChanges.Count == 2,
                "莉娅女王之鞭不应自动改写必要气力。");
            Assert(liaChanges[0].Warning.IndexOf("不会自动改写必要气力") >= 0,
                "莉娅女王之鞭没有提示必要气力未核实。");
            R3DiagnosticResult liaIssues = R3Diagnostics.Analyze(loaded, drafts);
            R3DiagnosticIssue liaSpIssue = FindIssue(
                liaIssues, R3DiagnosticCode.WeaponSpCostUnverified);
            Assert(liaSpIssue != null && !liaSpIssue.CanAutoFix,
                "莉娅女王之鞭未核实气力没有列为人工确认。");
            R3RepairResult liaRepair = R3Diagnostics.Repair(loaded, drafts);
            Assert(!liaRepair.Changed &&
                liaRepair.Drafts[(int)liaId].WeaponSpCost == 5,
                "莉娅未核实气力被体检自动改写。");
        }

        private static void TestStoryItems()
        {
            int[] expectedVariables =
            {
                265, 266, 267, 446, 449, 478,
                509, 444, 259, 216, 254, 204
            };
            HashSet<int> uniqueVariables = new HashSet<int>();
            Assert(
                R3StoryItemCatalog.Fields.Count == expectedVariables.Length,
                "剧情物品目录数量不正确。");
            for (int index = 0; index < expectedVariables.Length; index++)
            {
                R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
                Assert(
                    definition.VariableIndex == expectedVariables[index] &&
                    uniqueVariables.Add(definition.VariableIndex),
                    "剧情物品变量映射或顺序不正确。");
                Assert(
                    R3Profile.GetKnownLabel(definition.VariableIndex)
                        .IndexOf("剧情物品：" + definition.Name) >= 0,
                    "剧情物品没有进入已知变量标签。");
            }

            byte[] originalBytes = TestFixtures.BuildSystem38Save();
            SaveContainer original = SaveContainer.FromBytes(originalBytes);
            R3LoadedValues loaded = R3Profile.Read(original);
            Assert(
                loaded.StoryItems.Count == expectedVariables.Length,
                "剧情物品读取数量不正确。");

            for (int index = 0; index < loaded.StoryItems.Count; index++)
            {
                Assert(loaded.StoryItems[index] == 0, "合成剧情物品初始值错误。");
                List<int> storyDrafts = new List<int>(loaded.StoryItems);
                storyDrafts[index] = 1;
                List<R3FieldChange> changes = R3Profile.BuildAllChanges(
                    loaded,
                    loaded.Money,
                    new List<int>(loaded.Items),
                    new List<int>(loaded.Settings),
                    storyDrafts,
                    R3Profile.CreateOriginalDrafts(loaded));
                R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
                Assert(
                    changes.Count == 1 &&
                    changes[0].Field == R3FieldId.StoryItem &&
                    changes[0].VariableIndex == definition.VariableIndex,
                    "剧情物品变更目标不正确。");
                Assert(
                    definition.IsRisky
                        ? changes[0].Warning.Length > 0
                        : changes[0].Warning.Length == 0,
                    "剧情物品风险标记与警告不一致。");

                SaveContainer proposed = R3Profile.ApplyChanges(
                    originalBytes,
                    changes);
                R3LoadedValues written = R3Profile.Read(proposed);
                Assert(
                    written.StoryItems[index] == 1 &&
                    loaded.StoryItems[index] == 0,
                    "剧情物品写入或原值隔离不正确。");
                if (index == 0)
                {
                    byte[] candidate = proposed.ToArray();
                    AssertOnlyAllowedBytesChanged(
                        originalBytes,
                        candidate,
                        ReadInt32(originalBytes, SaveContainer.VarSysOffset),
                        changes);
                }
            }

            List<R3FieldChange> legacyChanges = R3Profile.BuildAllChanges(
                loaded,
                loaded.Money,
                new List<int>(loaded.Items),
                new List<int>(loaded.Settings),
                R3Profile.CreateOriginalDrafts(loaded));
            Assert(
                legacyChanges.Count == 0,
                "旧入口无依据改写了剧情物品。");

            byte[] unusualOldBytes = TestFixtures.BuildSystem38Save();
            int pageOffset = ReadInt32(
                unusualOldBytes,
                SaveContainer.VarSysOffset);
            TestFixtures.SetValue(unusualOldBytes, pageOffset, 265, 9);
            R3LoadedValues unusualOld = R3Profile.Read(
                SaveContainer.FromBytes(unusualOldBytes));
            List<int> unusualOldDrafts =
                new List<int>(unusualOld.StoryItems);
            unusualOldDrafts[0] = 1;
            List<R3FieldChange> unusualOldChanges = R3Profile.BuildAllChanges(
                unusualOld,
                unusualOld.Money,
                new List<int>(unusualOld.Items),
                new List<int>(unusualOld.Settings),
                unusualOldDrafts,
                R3Profile.CreateOriginalDrafts(unusualOld));
            Assert(
                unusualOldChanges.Count == 1 &&
                unusualOldChanges[0].Warning.IndexOf("原值 9") >= 0,
                "剧情物品非标准原值没有保留并警告。");

            List<int> unusualNewDrafts = new List<int>(loaded.StoryItems);
            unusualNewDrafts[0] = 9;
            List<R3FieldChange> unusualNewChanges = R3Profile.BuildAllChanges(
                loaded,
                loaded.Money,
                new List<int>(loaded.Items),
                new List<int>(loaded.Settings),
                unusualNewDrafts,
                R3Profile.CreateOriginalDrafts(loaded));
            Assert(
                unusualNewChanges.Count == 1 &&
                unusualNewChanges[0].Warning.IndexOf("不在已核实选项范围内") >= 0,
                "剧情物品非标准新值没有警告。");

            ExpectInvalid(
                delegate
                {
                    List<int> invalidDrafts =
                        new List<int>(loaded.StoryItems);
                    invalidDrafts[0] = 65536;
                    R3Profile.BuildAllChanges(
                        loaded,
                        loaded.Money,
                        new List<int>(loaded.Items),
                        new List<int>(loaded.Settings),
                        invalidDrafts,
                        R3Profile.CreateOriginalDrafts(loaded));
                },
                "剧情物品数值越界");
        }

        private static void TestAdvancedVariables()
        {
            byte[] originalBytes = TestFixtures.BuildSystem38Save();
            SaveContainer original = SaveContainer.FromBytes(originalBytes);
            SavePageInfo pageZero;
            Assert(
                original.TryGetPage(0, out pageZero) &&
                pageZero.ValueCount == 65537,
                "合成存档页 0 长度不符合测试前提。");
            R3LoadedValues loaded = R3Profile.Read(original);
            Assert(
                loaded.PageZeroValueCount == pageZero.ValueCount,
                "高级变量页长度没有随存档读取。");
            List<R3FieldChange> normalChanges = R3Profile.BuildAllChanges(
                loaded,
                loaded.Money,
                new List<int>(loaded.Items),
                new List<int>(loaded.Settings),
                new List<int>(loaded.StoryItems),
                R3Profile.CreateOriginalDrafts(loaded));
            Assert(normalChanges.Count == 0, "高级变量测试初始变更不为空。");

            int unknownIndex = 0;
            while (R3Profile.GetKnownLabel(unknownIndex).Length > 0)
                unknownIndex++;
            int oldValue = original.GetValue(0, unknownIndex);
            int newValue = oldValue == 0 ? 1 : 0;
            R3FieldChange unknown = R3Profile.BuildAdvancedVariableChange(
                original,
                unknownIndex,
                newValue,
                normalChanges);
            Assert(
                unknown != null &&
                unknown.Field == R3FieldId.AdvancedVariable &&
                unknown.Warning.IndexOf("没有已核实的脚本语义") >= 0,
                "未知高级变量没有生成明确警告。");
            SaveContainer unknownApplied = R3Profile.ApplyChanges(
                originalBytes,
                new List<R3FieldChange> { unknown });
            Assert(
                unknownApplied.GetValue(0, unknownIndex) == newValue &&
                original.GetValue(0, unknownIndex) == oldValue,
                "高级变量写入或原值隔离不正确。");
            AssertOnlyAllowedBytesChanged(
                originalBytes,
                unknownApplied.ToArray(),
                ReadInt32(originalBytes, SaveContainer.VarSysOffset),
                new List<R3FieldChange> { unknown });

            R3FieldChange same = R3Profile.BuildAdvancedVariableChange(
                original,
                unknownIndex,
                oldValue,
                normalChanges);
            Assert(same == null, "高级变量同值草稿没有清除。");

            R3FieldChange known = R3Profile.BuildAdvancedVariableChange(
                original,
                254,
                1,
                normalChanges);
            Assert(
                known != null &&
                known.Warning.IndexOf("已有已确认含义") >= 0 &&
                known.Warning.IndexOf("乘 10") >= 0,
                "已知高级变量没有生成覆盖警告。");

            int maximumIndex = pageZero.ValueCount - 1;
            int maximumOld = original.GetValue(0, maximumIndex);
            int maximumNew = maximumOld == 0 ? 1 : 0;
            R3FieldChange maximum = R3Profile.BuildAdvancedVariableChange(
                original,
                maximumIndex,
                maximumNew,
                normalChanges);
            Assert(maximum != null, "页 0 最后索引不能进入高级变量草稿。");
            SaveContainer maximumApplied = R3Profile.ApplyChanges(
                originalBytes,
                new List<R3FieldChange> { maximum });
            Assert(
                maximumApplied.GetValue(0, maximumIndex) == maximumNew,
                "页 0 最后索引没有按实际页长度写入。");

            List<R3FieldChange> moneyChanges = R3Profile.BuildChanges(
                loaded,
                999,
                5,
                70);
            ExpectInvalid(
                delegate
                {
                    R3Profile.BuildAdvancedVariableChange(
                        original,
                        R3Profile.Money,
                        1000,
                        moneyChanges);
                },
                "高级变量与普通字段重复目标");
            ExpectInvalid(
                delegate
                {
                    R3Profile.BuildAdvancedVariableChange(
                        original,
                        -1,
                        1,
                        normalChanges);
                },
                "高级变量负索引");
            ExpectInvalid(
                delegate
                {
                    R3Profile.BuildAdvancedVariableChange(
                        original,
                        pageZero.ValueCount,
                        1,
                        normalChanges);
                },
                "高级变量页末尾越界索引");
            ExpectInvalid(
                delegate
                {
                    R3Profile.BuildAdvancedVariableChange(
                        original,
                        unknownIndex,
                        -1,
                        normalChanges);
                },
                "高级变量负值");
            ExpectInvalid(
                delegate
                {
                    R3Profile.BuildAdvancedVariableChange(
                        original,
                        unknownIndex,
                        65536,
                        normalChanges);
                },
                "高级变量超过 16 位");
        }

        private static void TestBatchAtomicity()
        {
            byte[] bytes = TestFixtures.BuildSystem38Save();
            SaveContainer save = SaveContainer.FromBytes(bytes);
            R3LoadedValues loaded = R3Profile.Read(save);
            List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(loaded);
            drafts[(int)R3CharacterId.Kanami].Hp =
                (int)R3Profile.GetCharacterDefinition(R3CharacterId.Kanami).CalculateHpMax(25) + 1;
            ExpectInvalid(
                delegate { R3Profile.BuildAllChanges(loaded, 999, 5, drafts); },
                "批量变更中一个角色非法");
            Assert(drafts[0].Hp == 70 && drafts[(int)R3CharacterId.Kanami].Hp == 96,
                "批量校验失败后草稿出现部分修改。");

            List<R3FieldChange> changes = R3Profile.BuildChanges(loaded, 999, 5, 70);
            List<R3FieldChange> duplicated = new List<R3FieldChange>();
            duplicated.Add(changes[0]);
            duplicated.Add(changes[0]);
            ExpectInvalid(
                delegate { R3Profile.ApplyChanges(bytes, duplicated); },
                "重复目标变量");

            byte[] otherBytes = TestFixtures.BuildSystem38Save();
            int pageOffset = ReadInt32(otherBytes, SaveContainer.VarSysOffset);
            TestFixtures.SetValue(otherBytes, pageOffset, R3Profile.Money, 777);
            R3LoadedValues otherLoaded = R3Profile.Read(SaveContainer.FromBytes(otherBytes));
            List<R3FieldChange> staleChanges = R3Profile.BuildChanges(otherLoaded, 999, 5, 70);
            ExpectInvalid(
                delegate { R3Profile.ApplyChanges(bytes, staleChanges); },
                "变更原值与当前存档不一致");
        }

        private static void TestRealSave(string sourcePath)
        {
            string source = Path.GetFullPath(sourcePath);
            if (!File.Exists(source))
                throw new FileNotFoundException("找不到真实存档。", source);

            string tempRoot = CreateTempRoot("rance3-real-v020-");
            try
            {
                string working = Path.Combine(tempRoot, "RANCE3SA.asd");
                File.Copy(source, working, false);
                byte[] original = File.ReadAllBytes(working);
                SaveContainer save = SaveContainer.FromBytes(original);
                R3LoadedValues values = R3Profile.Read(save);

                Assert(values.Characters.Count == 8, "真实存档角色数量不正确。");

                List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(values);
                R3DiagnosticResult diagnostic = R3Diagnostics.Analyze(values, drafts);
                Assert(diagnostic != null, "真实存档副本无法执行体检。");
                R3RepairResult diagnosticRepair = R3Diagnostics.Repair(values, drafts);
                drafts = new List<R3CharacterDraft>(diagnosticRepair.Drafts);
                Assert(
                    R3Diagnostics.Analyze(values, drafts).AutoFixableCount == 0,
                    "真实存档副本的体检自动修复没有清空可修复项。");
                R3CharacterValues growthCharacter = null;
                for (int index = 0; index < values.Characters.Count; index++)
                {
                    R3CharacterValues growthCandidate = values.Characters[index];
                    R3CharacterDef definition = growthCandidate.Definition;
                    if (!growthCandidate.IsPresent ||
                        growthCandidate.Level >= definition.MaximumGrowthLevel ||
                        definition.CalculateUpgradeCost(growthCandidate.Level) > R3Profile.MaxUInt16)
                    {
                        continue;
                    }

                    R3CharacterDraft candidateDraft = drafts[index];
                    candidateDraft.Exp = (int)definition.CalculateUpgradeCost(growthCandidate.Level);
                    R3GrowthResult candidateGrowth = R3Profile.ApplyLevelUp(
                        growthCandidate,
                        candidateDraft,
                        growthCandidate.Level + 1);
                    drafts[index] = candidateGrowth.Draft;
                    growthCharacter = growthCandidate;
                    break;
                }
                Assert(growthCharacter != null, "真实存档中没有可用于成长助手副本测试的角色。");

                int money = values.Money == R3Profile.MaxUInt16
                    ? values.Money - 1
                    : values.Money + 1;
                int item = values.HealingHerb == R3Profile.MaxUInt16
                    ? values.HealingHerb - 1
                    : values.HealingHerb + 1;
                List<int> storyItems = new List<int>(values.StoryItems);
                int storyIndex = 10;
                storyItems[storyIndex] = values.StoryItems[storyIndex] == 0
                    ? 1
                    : 0;
                List<int> itemDrafts = new List<int>(values.Items);
                itemDrafts[R3ItemCatalog.HealingHerbIndex] = item;
                List<R3FieldChange> changes = R3Profile.BuildAllChanges(
                    values,
                    money,
                    itemDrafts,
                    new List<int>(values.Settings),
                    storyItems,
                    drafts);
                SavePageInfo realPageZero;
                Assert(
                    save.TryGetPage(0, out realPageZero),
                    "真实存档副本缺少页 0。");
                int maximumVariableIndex = realPageZero.ValueCount - 1;
                int maximumValue = save.GetValue(0, maximumVariableIndex);
                R3FieldChange advanced = R3Profile.BuildAdvancedVariableChange(
                    save,
                    maximumVariableIndex,
                    maximumValue == 0 ? 1 : 0,
                    changes);
                Assert(
                    advanced != null,
                    "真实存档副本没有形成高级变量边界改动。");
                changes.Add(advanced);
                Assert(
                    changes.Count >= 7,
                    "真实存档副本没有形成足够的联动改动。");

                SaveContainer proposed = R3Profile.ApplyChanges(original, changes);
                byte[] candidate = proposed.ToArray();
                int pageOffset = ReadInt32(original, SaveContainer.VarSysOffset);
                AssertOnlyAllowedBytesChanged(original, candidate, pageOffset, changes);

                SaveWriteResult result = SaveWriter.Write(proposed, working, original);
                Assert(BytesEqual(File.ReadAllBytes(working), candidate), "真实副本写入结果不一致。");
                Assert(BytesEqual(File.ReadAllBytes(result.BackupPath), original), "真实副本 .bak 不一致。");

                SaveWriteResult restored = SaveWriter.RestoreBackup(working, candidate);
                Assert(BytesEqual(File.ReadAllBytes(working), original), "真实副本恢复失败。");
                Assert(BytesEqual(File.ReadAllBytes(restored.PreRestoreBackupPath), candidate),
                    "真实副本恢复前备份失败。");

                BackupEntry historyOriginal = BackupHistory.CreateSnapshot(
                    working,
                    SnapshotKind.Auto,
                    "real copy original");
                Assert(historyOriginal.Kind == SnapshotKind.Original &&
                    BytesEqual(File.ReadAllBytes(historyOriginal.FilePath), original),
                    "真实副本首次历史快照不是原始存档。");
                SaveWriter.Write(proposed, working, original);
                RestoreSnapshotResult historyRestored = BackupHistory.RestoreSnapshot(
                    working,
                    historyOriginal.FilePath,
                    candidate);
                Assert(BytesEqual(File.ReadAllBytes(working), original),
                    "真实副本历史快照恢复失败。");
                Assert(historyRestored.BeforeRestoreSnapshot != null &&
                    BytesEqual(
                        File.ReadAllBytes(historyRestored.BeforeRestoreSnapshot.FilePath),
                        candidate),
                    "真实副本恢复前没有保存当前候选状态。");
            }
            finally
            {
                DeleteTempRoot(tempRoot);
            }
        }

        private static void AssertOnlyAllowedBytesChanged(
            byte[] original,
            byte[] candidate,
            int pageOffset,
            IList<R3FieldChange> changes)
        {
            bool[] allowed = new bool[original.Length];
            for (int index = 0; index < changes.Count; index++)
            {
                int offset = pageOffset + 16 + changes[index].VariableIndex * 2;
                allowed[offset] = true;
                allowed[offset + 1] = true;
            }
            for (int index = 0; index < original.Length; index++)
            {
                if (!allowed[index] && original[index] != candidate[index])
                    throw new InvalidDataException("非目标字节被修改：" + index);
            }
        }

        private static void AssertDraftEqual(
            R3CharacterDraft actual,
            R3CharacterDraft expected,
            string message)
        {
            Assert(actual.Level == expected.Level &&
                actual.Exp == expected.Exp &&
                actual.Hp == expected.Hp &&
                actual.Sp == expected.Sp &&
                actual.StoredHpMax == expected.StoredHpMax &&
                actual.StoredSpMax == expected.StoredSpMax,
                message);
        }

        private static void ExpectInvalid(Action action, string name)
        {
            try
            {
                action();
            }
            catch (Exception)
            {
                return;
            }
            throw new InvalidDataException("预期失败但没有拒绝：" + name);
        }

        private static void ExpectInvalidData(Action action, string name)
        {
            try
            {
                action();
            }
            catch (InvalidDataException)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    "预期为格式校验失败，但得到其他异常：" + name,
                    ex);
            }
            throw new InvalidDataException("预期格式校验失败但没有拒绝：" + name);
        }

        private static string CreateTempRoot(string prefix)
        {
            string systemTemp = Path.GetFullPath(Path.GetTempPath());
            string tempRoot = Path.GetFullPath(Path.Combine(
                systemTemp,
                prefix + Guid.NewGuid().ToString("N")));
            if (!tempRoot.StartsWith(systemTemp, StringComparison.OrdinalIgnoreCase))
                throw new IOException("临时目录越界。");
            Directory.CreateDirectory(tempRoot);
            return tempRoot;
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

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] leftHash = algorithm.ComputeHash(left);
                byte[] rightHash = algorithm.ComputeHash(right);
                for (int index = 0; index < leftHash.Length; index++)
                {
                    if (leftHash[index] != rightHash[index])
                        return false;
                }
                return true;
            }
        }

        private static int ReadInt32(byte[] bytes, int offset)
        {
            return bytes[offset]
                | (bytes[offset + 1] << 8)
                | (bytes[offset + 2] << 16)
                | (bytes[offset + 3] << 24);
        }

        private static void WriteInt32(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xff);
            bytes[offset + 1] = (byte)((value >> 8) & 0xff);
            bytes[offset + 2] = (byte)((value >> 16) & 0xff);
            bytes[offset + 3] = (byte)((value >> 24) & 0xff);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }
    }
}
