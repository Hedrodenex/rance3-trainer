using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace R3Trainer.Rance3
{
    public enum R3DiagnosticCode
    {
        HpAboveMaximum,
        SpAboveMaximum,
        StoredHpMaxMismatch,
        StoredSpMaxMismatch,
        LevelBelowInitial,
        LevelAboveTalentLimit,
        LevelBeyondRepresentable,
        DerivedMaximumBeyondStorage,
        UnknownWeapon,
        UnknownArmor,
        UnknownShield,
        WeaponPowerMismatch,
        WeaponSpCostMismatch,
        WeaponSpCostUnverified,
        ArmorDefenseMismatch,
        StorySensitiveEquipment
    }

    public sealed class R3DiagnosticIssue
    {
        public R3DiagnosticCode Code { get; private set; }
        public R3CharacterId CharacterId { get; private set; }
        public string CharacterName { get; private set; }
        public string FieldName { get; private set; }
        public long CurrentValue { get; private set; }
        public long ExpectedValue { get; private set; }
        public bool CanAutoFix { get; private set; }
        public string Message { get; private set; }

        public string ActionLabel
        {
            get { return CanAutoFix ? "可自动修复" : "需人工确认"; }
        }

        internal R3DiagnosticIssue(
            R3DiagnosticCode code,
            R3CharacterId characterId,
            string characterName,
            string fieldName,
            long currentValue,
            long expectedValue,
            bool canAutoFix,
            string message)
        {
            Code = code;
            CharacterId = characterId;
            CharacterName = characterName;
            FieldName = fieldName;
            CurrentValue = currentValue;
            ExpectedValue = expectedValue;
            CanAutoFix = canAutoFix;
            Message = message;
        }
    }

    public sealed class R3DiagnosticResult
    {
        public IList<R3DiagnosticIssue> Issues { get; private set; }

        public int AutoFixableCount
        {
            get
            {
                int count = 0;
                for (int index = 0; index < Issues.Count; index++)
                {
                    if (Issues[index].CanAutoFix)
                        count++;
                }
                return count;
            }
        }

        public int ManualReviewCount
        {
            get { return Issues.Count - AutoFixableCount; }
        }

        internal R3DiagnosticResult(IList<R3DiagnosticIssue> issues)
        {
            Issues = new ReadOnlyCollection<R3DiagnosticIssue>(issues);
        }
    }

    public sealed class R3RepairResult
    {
        public IList<R3CharacterDraft> Drafts { get; private set; }
        public int RepairedCount { get; private set; }
        public bool Changed { get { return RepairedCount > 0; } }

        internal R3RepairResult(
            IList<R3CharacterDraft> drafts,
            int repairedCount)
        {
            Drafts = new ReadOnlyCollection<R3CharacterDraft>(drafts);
            RepairedCount = repairedCount;
        }
    }

    public static class R3Diagnostics
    {
        public static R3DiagnosticResult Analyze(
            R3LoadedValues original,
            IList<R3CharacterDraft> drafts)
        {
            ValidateArguments(original, drafts);

            List<R3DiagnosticIssue> issues = new List<R3DiagnosticIssue>();
            for (int index = 0; index < original.Characters.Count; index++)
            {
                R3CharacterValues values = original.Characters[index];
                R3CharacterDraft draft = drafts[index];
                AnalyzeCharacter(values, draft, issues);
            }
            return new R3DiagnosticResult(issues);
        }

        public static R3RepairResult Repair(
            R3LoadedValues original,
            IList<R3CharacterDraft> drafts)
        {
            ValidateArguments(original, drafts);

            R3DiagnosticResult analysis = Analyze(original, drafts);
            List<R3CharacterDraft> repairedDrafts = new List<R3CharacterDraft>();
            for (int index = 0; index < drafts.Count; index++)
                repairedDrafts.Add(drafts[index].Clone());

            int repairedCount = 0;
            for (int index = 0; index < analysis.Issues.Count; index++)
            {
                R3DiagnosticIssue issue = analysis.Issues[index];
                if (!issue.CanAutoFix)
                    continue;

                R3CharacterDraft draft = repairedDrafts[(int)issue.CharacterId];
                if (issue.Code == R3DiagnosticCode.HpAboveMaximum)
                    draft.Hp = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.SpAboveMaximum)
                    draft.Sp = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.StoredHpMaxMismatch)
                    draft.StoredHpMax = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.StoredSpMaxMismatch)
                    draft.StoredSpMax = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.WeaponPowerMismatch)
                    draft.WeaponPower = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.WeaponSpCostMismatch)
                    draft.WeaponSpCost = checked((int)issue.ExpectedValue);
                else if (issue.Code == R3DiagnosticCode.ArmorDefenseMismatch)
                    draft.ArmorDefense = checked((int)issue.ExpectedValue);
                else
                    continue;
                repairedCount++;
            }

            for (int index = 0; index < repairedDrafts.Count; index++)
            {
                R3Profile.BuildCharacterChanges(
                    original.Characters[index],
                    repairedDrafts[index]);
            }

            return new R3RepairResult(repairedDrafts, repairedCount);
        }

        public static int GetInitialLevel(R3CharacterId id)
        {
            switch (id)
            {
                case R3CharacterId.Rance:
                    return 10;
                case R3CharacterId.Cielle:
                    return 10;
                case R3CharacterId.Kanami:
                    return 25;
                case R3CharacterId.Shizuka:
                    return 35;
                case R3CharacterId.Sel:
                    return 20;
                case R3CharacterId.Lia:
                    return 5;
                case R3CharacterId.Maris:
                    return 36;
                case R3CharacterId.Mili:
                    return 28;
                default:
                    throw new ArgumentOutOfRangeException("id");
            }
        }

        private static void AnalyzeCharacter(
            R3CharacterValues values,
            R3CharacterDraft draft,
            IList<R3DiagnosticIssue> issues)
        {
            ValidateRawValue(draft.Level, values.Definition.Name + "等级");
            ValidateRawValue(draft.Exp, values.Definition.Name + "经验");
            ValidateRawValue(draft.Hp, values.Definition.Name + "当前 HP");
            ValidateRawValue(draft.Sp, values.Definition.Name + "当前 SP");
            if (draft.StoredHpMax.HasValue)
                ValidateRawValue(draft.StoredHpMax.Value, values.Definition.Name + " HP 显示上限");
            if (draft.StoredSpMax.HasValue)
                ValidateRawValue(draft.StoredSpMax.Value, values.Definition.Name + " SP 显示上限");
            ValidateRawValue(draft.WeaponId, values.Definition.Name + "武器编号");
            ValidateRawValue(
                draft.WeaponPower,
                values.Definition.Name + values.Definition.WeaponPowerName);
            if (draft.WeaponSpCost.HasValue)
            {
                ValidateRawValue(
                    draft.WeaponSpCost.Value,
                    values.Definition.Name + "必要气力");
            }
            ValidateRawValue(draft.ArmorId, values.Definition.Name + "防具编号");
            ValidateRawValue(draft.ArmorDefense, values.Definition.Name + "防御力");

            R3CharacterDef definition = values.Definition;
            long hpMax = definition.CalculateHpMax(draft.Level);
            long spMax = definition.CalculateSpMax(draft.Level);

            if (draft.Hp > hpMax)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.HpAboveMaximum,
                    definition.Id,
                    definition.Name,
                    "当前 HP",
                    draft.Hp,
                    hpMax,
                    true,
                    String.Format(
                        "当前 HP {0} 超过等级 {1} 的派生上限 {2}；可夹到上限。",
                        draft.Hp,
                        draft.Level,
                        hpMax)));
            }
            if (draft.Sp > spMax)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.SpAboveMaximum,
                    definition.Id,
                    definition.Name,
                    "当前 SP",
                    draft.Sp,
                    spMax,
                    true,
                    String.Format(
                        "当前 SP {0} 超过等级 {1} 的派生上限 {2}；可夹到上限。",
                        draft.Sp,
                        draft.Level,
                        spMax)));
            }

            if (definition.HasStoredMaxima)
            {
                int storedHp = draft.StoredHpMax.HasValue
                    ? draft.StoredHpMax.Value
                    : values.StoredHpMax.Value;
                int storedSp = draft.StoredSpMax.HasValue
                    ? draft.StoredSpMax.Value
                    : values.StoredSpMax.Value;
                bool canFixStoredMaxima = hpMax <= R3Profile.MaxUInt16
                    && spMax <= R3Profile.MaxUInt16;

                if ((long)storedHp != hpMax)
                {
                    issues.Add(new R3DiagnosticIssue(
                        R3DiagnosticCode.StoredHpMaxMismatch,
                        definition.Id,
                        definition.Name,
                        "HP 上限/显示值",
                        storedHp,
                        hpMax,
                        canFixStoredMaxima,
                        canFixStoredMaxima
                            ? String.Format(
                                "存储的 HP 显示上限为 {0}，等级 {1} 的派生值为 {2}；可同步。",
                                storedHp,
                                draft.Level,
                                hpMax)
                            : String.Format(
                                "存储的 HP 显示上限为 {0}，等级 {1} 的派生值 {2} 超过 16 位范围；需人工确认。",
                                storedHp,
                                draft.Level,
                                hpMax)));
                }
                if ((long)storedSp != spMax)
                {
                    issues.Add(new R3DiagnosticIssue(
                        R3DiagnosticCode.StoredSpMaxMismatch,
                        definition.Id,
                        definition.Name,
                        "SP 上限/显示值",
                        storedSp,
                        spMax,
                        canFixStoredMaxima,
                        canFixStoredMaxima
                            ? String.Format(
                                "存储的 SP 显示上限为 {0}，等级 {1} 的派生值为 {2}；可同步。",
                                storedSp,
                                draft.Level,
                                spMax)
                            : String.Format(
                                "存储的 SP 显示上限为 {0}，等级 {1} 的派生值 {2} 超过 16 位范围；需人工确认。",
                                storedSp,
                                draft.Level,
                                spMax)));
                }
            }

            int initialLevel = GetInitialLevel(definition.Id);
            if (values.IsPresent && draft.Level < initialLevel)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.LevelBelowInitial,
                    definition.Id,
                    definition.Name,
                    "等级",
                    draft.Level,
                    initialLevel,
                    false,
                    String.Format(
                        "等级 {0} 低于已确认初始等级 {1}；可能来自异常修改，请人工确认，程序不会自动抬高。",
                        draft.Level,
                        initialLevel)));
            }

            if (definition.TalentLevelLimit > 0 &&
                draft.Level > definition.TalentLevelLimit)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.LevelAboveTalentLimit,
                    definition.Id,
                    definition.Name,
                    "等级",
                    draft.Level,
                    definition.TalentLevelLimit,
                    false,
                    String.Format(
                        "等级 {0} 超过才能限界 {1}；成长助手不会继续处理，请人工确认。",
                        draft.Level,
                        definition.TalentLevelLimit)));
            }

            if (draft.Level > definition.MaxRepresentableLevel)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.LevelBeyondRepresentable,
                    definition.Id,
                    definition.Name,
                    "等级",
                    draft.Level,
                    definition.MaxRepresentableLevel,
                    false,
                    String.Format(
                        "等级 {0} 超过可表示的等级上限 {1}；请人工确认。",
                        draft.Level,
                        definition.MaxRepresentableLevel)));
            }

            if (hpMax > R3Profile.MaxUInt16 || spMax > R3Profile.MaxUInt16)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.DerivedMaximumBeyondStorage,
                    definition.Id,
                    definition.Name,
                    "派生 HP/SP 上限",
                    draft.Level,
                    0,
                    false,
                    String.Format(
                        "等级 {0} 的派生上限为 HP {1} / SP {2}，超过 16 位存储范围；请人工确认。",
                        draft.Level,
                        hpMax,
                        spMax)));
            }

            AnalyzeEquipment(values, draft, issues);
        }

        private static void AnalyzeEquipment(
            R3CharacterValues values,
            R3CharacterDraft draft,
            IList<R3DiagnosticIssue> issues)
        {
            R3CharacterDef definition = values.Definition;
            R3CharacterEquipmentCatalog catalog =
                R3EquipmentCatalog.Get(definition.Id);

            R3EquipmentOption weapon = draft.WeaponId == 0
                ? null
                : catalog.FindWeapon(draft.WeaponId);
            if (draft.WeaponId != 0 && weapon == null)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.UnknownWeapon,
                    definition.Id,
                    definition.Name,
                    "武器编号",
                    draft.WeaponId,
                    0,
                    false,
                    String.Format(
                        "武器编号 {0} 未在已核实的 {1} 武器目录中；将保留原值，程序不会自动改写。",
                        draft.WeaponId,
                        definition.Name)));
            }
            else if (weapon != null)
            {
                if (draft.WeaponPower != weapon.Power)
                {
                    issues.Add(new R3DiagnosticIssue(
                        R3DiagnosticCode.WeaponPowerMismatch,
                        definition.Id,
                        definition.Name,
                        definition.WeaponPowerName,
                        draft.WeaponPower,
                        weapon.Power,
                        true,
                        String.Format(
                            "武器“{0}”（编号 {1}）的已核实{2}为 {3}，当前草稿为 {4}；可自动同步到规则值。",
                            weapon.Name,
                            weapon.Id,
                            definition.WeaponPowerName,
                            weapon.Power,
                            draft.WeaponPower)));
                }

                if (definition.HasWeaponSpCost)
                {
                    int spCost = draft.WeaponSpCost.HasValue
                        ? draft.WeaponSpCost.Value
                        : (values.WeaponSpCost.HasValue
                            ? values.WeaponSpCost.Value
                            : 0);
                    if (weapon.HasSpCost)
                    {
                        if (spCost != weapon.SpCost)
                        {
                            issues.Add(new R3DiagnosticIssue(
                                R3DiagnosticCode.WeaponSpCostMismatch,
                                definition.Id,
                                definition.Name,
                                "必要气力",
                                spCost,
                                weapon.SpCost,
                                true,
                                String.Format(
                                    "武器“{0}”（编号 {1}）的已核实必要气力为 {2}，当前草稿为 {3}；可自动同步到规则值。",
                                    weapon.Name,
                                    weapon.Id,
                                    weapon.SpCost,
                                    spCost)));
                        }
                    }
                    else
                    {
                        issues.Add(new R3DiagnosticIssue(
                            R3DiagnosticCode.WeaponSpCostUnverified,
                            definition.Id,
                            definition.Name,
                            "必要气力",
                            spCost,
                            0,
                            false,
                            String.Format(
                                "武器“{0}”没有已确认的必要气力联动规则；当前值 {1} 将保留，请人工确认。",
                                weapon.Name,
                                spCost)));
                    }
                }

                if (definition.Id == R3CharacterId.Rance &&
                    (weapon.Id == 7 || weapon.Id == 8))
                {
                    AddStorySensitiveIssue(
                        definition,
                        "武器",
                        weapon.Id,
                        String.Format(
                            "武器“{0}”位于后期装备范围，可能影响剧情分支；请人工确认。",
                            weapon.Name),
                        issues);
                }
            }

            R3EquipmentOption armor = draft.ArmorId == 0
                ? null
                : catalog.FindArmor(draft.ArmorId);
            if (draft.ArmorId != 0 && armor == null)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.UnknownArmor,
                    definition.Id,
                    definition.Name,
                    "防具编号",
                    draft.ArmorId,
                    0,
                    false,
                    String.Format(
                        "防具编号 {0} 未在已核实的 {1} 防具目录中；将保留原值，程序不会自动改写。",
                        draft.ArmorId,
                        definition.Name)));
            }
            else if (armor != null)
            {
                if (draft.ArmorDefense != armor.Power)
                {
                    issues.Add(new R3DiagnosticIssue(
                        R3DiagnosticCode.ArmorDefenseMismatch,
                        definition.Id,
                        definition.Name,
                        "防御力",
                        draft.ArmorDefense,
                        armor.Power,
                        true,
                        String.Format(
                            "防具“{0}”（编号 {1}）的已核实防御力为 {2}，当前草稿为 {3}；可自动同步到规则值。",
                            armor.Name,
                            armor.Id,
                            armor.Power,
                            draft.ArmorDefense)));
                }

                if (definition.Id == R3CharacterId.Rance && armor.Id == 6)
                {
                    AddStorySensitiveIssue(
                        definition,
                        "防具",
                        armor.Id,
                        String.Format(
                            "防具“{0}”位于后期装备范围，可能影响剧情分支；请人工确认。",
                            armor.Name),
                        issues);
                }
            }

            if (values.ShieldId.HasValue &&
                values.ShieldId.Value != 0 &&
                R3EquipmentCatalog.GetShieldName(values.ShieldId.Value) == null)
            {
                issues.Add(new R3DiagnosticIssue(
                    R3DiagnosticCode.UnknownShield,
                    definition.Id,
                    definition.Name,
                    "盾牌（只读）",
                    values.ShieldId.Value,
                    0,
                    false,
                    String.Format(
                        "盾牌编号 {0} 未识别；该字段只读，程序不会改写。",
                        values.ShieldId.Value)));
            }
        }

        private static void AddStorySensitiveIssue(
            R3CharacterDef definition,
            string fieldName,
            long currentValue,
            string message,
            IList<R3DiagnosticIssue> issues)
        {
            issues.Add(new R3DiagnosticIssue(
                R3DiagnosticCode.StorySensitiveEquipment,
                definition.Id,
                definition.Name,
                fieldName,
                currentValue,
                0,
                false,
                message));
        }

        private static void ValidateArguments(
            R3LoadedValues original,
            IList<R3CharacterDraft> drafts)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (drafts == null)
                throw new ArgumentNullException("drafts");
            if (drafts.Count != original.Characters.Count)
                throw new ArgumentException("角色草稿数量与角色清单不一致。", "drafts");
            for (int index = 0; index < drafts.Count; index++)
            {
                if (drafts[index] == null)
                    throw new ArgumentException("角色草稿中包含空项。", "drafts");
            }
        }

        private static void ValidateRawValue(int value, string name)
        {
            if (value < 0 || value > R3Profile.MaxUInt16)
            {
                throw new InvalidOperationException(String.Format(
                    "{0} 必须位于 0 到 {1}。",
                    name,
                    R3Profile.MaxUInt16));
            }
        }
    }
}
