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
                Assert(values.Characters[0].Level == 10 &&
                    values.Characters[0].Hp == 70 &&
                    values.Characters[0].Sp == 90,
                    "真实初始存档兰斯角色值不一致。");
                Assert(values.Characters[1].Level == 10 &&
                    values.Characters[1].Hp == 34 &&
                    values.Characters[1].Sp == 90,
                    "真实初始存档希露角色值不一致。");
                Assert(values.Characters[2].Level == 25 &&
                    values.Characters[2].Hp == 95 &&
                    values.Characters[2].Sp == 425,
                    "真实初始存档加奈美角色值不一致。");
                Assert(values.Characters[3].Level == 35 &&
                    values.Characters[3].Hp == 84 &&
                    values.Characters[3].Sp == 240,
                    "真实初始存档志津香角色值不一致。");

                List<R3CharacterDraft> drafts = R3Profile.CreateOriginalDrafts(values);
                drafts[(int)R3CharacterId.Rance].Exp = 123;
                R3CharacterValues kanami = R3Profile.GetCharacter(values, R3CharacterId.Kanami);
                R3CharacterDraft kanamiDraft = drafts[(int)R3CharacterId.Kanami];
                kanamiDraft.Exp = (int)kanami.Definition.CalculateUpgradeCost(kanami.Level);
                R3GrowthResult kanamiGrowth = R3Profile.ApplyLevelUp(
                    kanami,
                    kanamiDraft,
                    26);
                drafts[(int)R3CharacterId.Kanami] = kanamiGrowth.Draft;

                int money = values.Money == 5000 ? 5001 : 5000;
                int item = values.HealingHerb < 65535
                    ? values.HealingHerb + 2
                    : values.HealingHerb - 1;
                List<R3FieldChange> changes = R3Profile.BuildAllChanges(
                    values,
                    money,
                    item,
                    drafts);
                Assert(changes.Count == 6, "真实初始存档没有形成预期的六项改动。");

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
