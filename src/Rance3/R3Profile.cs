using System;
using System.Collections.Generic;
using System.IO;
using R3Trainer.Core;

namespace R3Trainer.Rance3
{
    public enum R3FieldId
    {
        Money,
        HealingHerb,
        CharacterLevel,
        CharacterExp,
        CharacterHp,
        CharacterSp,
        CharacterHpDisplayMax,
        CharacterSpDisplayMax
    }

    public enum R3CharacterId
    {
        Rance = 0,
        Cielle = 1,
        Kanami = 2,
        Shizuka = 3,
        Sel = 4,
        Lia = 5,
        Maris = 6,
        Mili = 7
    }

    public sealed class R3CharacterDef
    {
        public R3CharacterId Id { get; private set; }
        public string Name { get; private set; }
        public int PresenceVariable { get; private set; }
        public int FollowPresenceVariable { get; private set; }
        public int HpVariable { get; private set; }
        public int HpMaxVariable { get; private set; }
        public int SpVariable { get; private set; }
        public int SpMaxVariable { get; private set; }
        public int ExpVariable { get; private set; }
        public int LevelVariable { get; private set; }
        public int BaseUpgradeCost { get; private set; }
        public int TalentLevelLimit { get; private set; }
        public int HpPerLevel { get; private set; }
        public int HpBase { get; private set; }
        public int SpPerLevel { get; private set; }
        public int SpBase { get; private set; }
        public int MaxRepresentableLevel { get; private set; }

        internal R3CharacterDef(
            R3CharacterId id,
            string name,
            int presenceVariable,
            int followPresenceVariable,
            int hpVariable,
            int hpMaxVariable,
            int spVariable,
            int spMaxVariable,
            int expVariable,
            int levelVariable,
            int baseUpgradeCost,
            int talentLevelLimit,
            int hpPerLevel,
            int hpBase,
            int spPerLevel,
            int spBase)
        {
            Id = id;
            Name = name;
            PresenceVariable = presenceVariable;
            FollowPresenceVariable = followPresenceVariable;
            HpVariable = hpVariable;
            HpMaxVariable = hpMaxVariable;
            SpVariable = spVariable;
            SpMaxVariable = spMaxVariable;
            ExpVariable = expVariable;
            LevelVariable = levelVariable;
            BaseUpgradeCost = baseUpgradeCost;
            TalentLevelLimit = talentLevelLimit;
            HpPerLevel = hpPerLevel;
            HpBase = hpBase;
            SpPerLevel = spPerLevel;
            SpBase = spBase;
            MaxRepresentableLevel = CalculateMaxRepresentableLevel(
                hpPerLevel,
                hpBase,
                spPerLevel,
                spBase);
        }

        public bool HasStoredMaxima
        {
            get { return HpMaxVariable >= 0 && SpMaxVariable >= 0; }
        }

        public int MaximumGrowthLevel
        {
            get
            {
                if (TalentLevelLimit > 0 && TalentLevelLimit < MaxRepresentableLevel)
                    return TalentLevelLimit;
                return MaxRepresentableLevel;
            }
        }

        public long CalculateHpMax(int level)
        {
            ValidateLevel(level);
            return (long)level * HpPerLevel + HpBase;
        }

        public long CalculateSpMax(int level)
        {
            ValidateLevel(level);
            return (long)level * SpPerLevel + SpBase;
        }

        public long CalculateUpgradeCost(int currentLevel)
        {
            ValidateLevel(currentLevel);
            if (currentLevel > 50)
                return BaseUpgradeCost + (long)currentLevel * 300L;
            if (currentLevel > 40)
                return BaseUpgradeCost + (long)currentLevel * 200L;
            if (currentLevel > 30)
                return BaseUpgradeCost + (long)currentLevel * 100L;
            if (currentLevel > 20)
                return BaseUpgradeCost + (long)currentLevel * 50L;
            return BaseUpgradeCost + (long)currentLevel * 10L;
        }

        public override string ToString()
        {
            return Name;
        }

        private static int CalculateMaxRepresentableLevel(
            int hpPerLevel,
            int hpBase,
            int spPerLevel,
            int spBase)
        {
            int hpLevel = (R3Profile.MaxUInt16 - hpBase) / hpPerLevel;
            int spLevel = (R3Profile.MaxUInt16 - spBase) / spPerLevel;
            return Math.Min(Math.Min(hpLevel, spLevel), R3Profile.MaxUInt16);
        }

        private static void ValidateLevel(int level)
        {
            if (level < 0 || level > R3Profile.MaxUInt16)
                throw new ArgumentOutOfRangeException("level");
        }
    }

    public sealed class R3CharacterValues
    {
        public R3CharacterDef Definition { get; private set; }
        public int Level { get; private set; }
        public int Exp { get; private set; }
        public int Hp { get; private set; }
        public int Sp { get; private set; }
        public int? StoredHpMax { get; private set; }
        public int? StoredSpMax { get; private set; }
        public bool IsPresent { get; private set; }

        public long CalculatedHpMax
        {
            get { return Definition.CalculateHpMax(Level); }
        }

        public long CalculatedSpMax
        {
            get { return Definition.CalculateSpMax(Level); }
        }

        internal R3CharacterValues(
            R3CharacterDef definition,
            int level,
            int exp,
            int hp,
            int sp,
            int? storedHpMax,
            int? storedSpMax,
            bool isPresent)
        {
            Definition = definition;
            Level = level;
            Exp = exp;
            Hp = hp;
            Sp = sp;
            StoredHpMax = storedHpMax;
            StoredSpMax = storedSpMax;
            IsPresent = isPresent;
        }

        public R3CharacterDraft ToDraft()
        {
            return R3CharacterDraft.FromValues(this);
        }
    }

    public sealed class R3CharacterDraft
    {
        public int Level { get; set; }
        public int Exp { get; set; }
        public int Hp { get; set; }
        public int Sp { get; set; }
        public int? StoredHpMax { get; set; }
        public int? StoredSpMax { get; set; }

        public static R3CharacterDraft FromValues(R3CharacterValues values)
        {
            if (values == null)
                throw new ArgumentNullException("values");
            return new R3CharacterDraft
            {
                Level = values.Level,
                Exp = values.Exp,
                Hp = values.Hp,
                Sp = values.Sp,
                StoredHpMax = values.StoredHpMax,
                StoredSpMax = values.StoredSpMax
            };
        }

        public R3CharacterDraft Clone()
        {
            return new R3CharacterDraft
            {
                Level = Level,
                Exp = Exp,
                Hp = Hp,
                Sp = Sp,
                StoredHpMax = StoredHpMax,
                StoredSpMax = StoredSpMax
            };
        }
    }

    public sealed class R3GrowthResult
    {
        public R3CharacterDraft Draft { get; private set; }
        public bool Changed { get; private set; }
        public string Message { get; private set; }
        public int LevelsGained { get; private set; }
        public long ExperienceSpent { get; private set; }

        internal R3GrowthResult(
            R3CharacterDraft draft,
            bool changed,
            string message,
            int levelsGained,
            long experienceSpent)
        {
            Draft = draft;
            Changed = changed;
            Message = message;
            LevelsGained = levelsGained;
            ExperienceSpent = experienceSpent;
        }
    }

    public sealed class R3FieldChange
    {
        public R3FieldId Field { get; private set; }
        public int CharacterIndex { get; private set; }
        public int VariableIndex { get; private set; }
        public string Name { get; private set; }
        public int OldValue { get; private set; }
        public int NewValue { get; private set; }
        public string Warning { get; private set; }

        internal R3FieldChange(
            R3FieldId field,
            int characterIndex,
            int variableIndex,
            string name,
            int oldValue,
            int newValue,
            string warning)
        {
            Field = field;
            CharacterIndex = characterIndex;
            VariableIndex = variableIndex;
            Name = name;
            OldValue = oldValue;
            NewValue = newValue;
            Warning = warning;
        }
    }

    public sealed class R3LoadedValues
    {
        public int Money { get; private set; }
        public int HealingHerb { get; private set; }
        public IList<R3CharacterValues> Characters { get; private set; }

        public int RanceHp { get { return Characters[0].Hp; } }
        public int RanceLevel { get { return Characters[0].Level; } }
        public int RanceHpMax { get { return (int)Characters[0].CalculatedHpMax; } }

        internal R3LoadedValues(
            int money,
            int healingHerb,
            IList<R3CharacterValues> characters)
        {
            Money = money;
            HealingHerb = healingHerb;
            Characters = characters;
        }
    }

    public sealed class R3SlotInfo
    {
        public string FilePath { get; private set; }
        public string FileName { get; private set; }
        public int SlotIndex { get; private set; }
        public char SlotLetter { get; private set; }
        public long Length { get; private set; }
        public DateTime LastWriteTime { get; private set; }

        internal R3SlotInfo(
            string filePath,
            string fileName,
            int slotIndex,
            char slotLetter,
            long length,
            DateTime lastWriteTime)
        {
            FilePath = filePath;
            FileName = fileName;
            SlotIndex = slotIndex;
            SlotLetter = slotLetter;
            Length = length;
            LastWriteTime = lastWriteTime;
        }

        public override string ToString()
        {
            return String.Format(
                "槽位 {0:00} · {1} · {2:N0} 字节 · {3:yyyy-MM-dd HH:mm}",
                SlotIndex + 1,
                FileName,
                Length,
                LastWriteTime);
        }
    }

    public static class R3Profile
    {
        public const int Money = 93;
        public const int RanceHp = 95;
        public const int RanceLevel = 100;
        public const int HealingHerb = 190;
        public const int MaxUInt16 = 65535;
        public const string GameExecutableName = "RANCE3.exe";
        public const string PrimaryAldName = "RANCE3SA.ALD";

        private const string SlotPrefix = "RANCE3S";
        private const string SlotSuffix = ".asd";

        private static readonly R3CharacterDef[] characterDefinitions =
        {
            new R3CharacterDef(
                R3CharacterId.Rance, "兰斯", 94, -1,
                95, 96, 97, 98, 99, 100, 200, 0, 5, 20, 6, 30),
            new R3CharacterDef(
                R3CharacterId.Cielle, "希露", -1, 94,
                107, 108, 109, 110, 111, 112, 250, 0, 2, 14, 6, 30),
            new R3CharacterDef(
                R3CharacterId.Kanami, "加奈美", 117, -1,
                119, -1, 120, -1, 121, 122, 300, 42, 3, 20, 15, 50),
            new R3CharacterDef(
                R3CharacterId.Shizuka, "志津香", 132, -1,
                134, -1, 135, -1, 136, 137, 250, 60, 2, 14, 6, 30),
            new R3CharacterDef(
                R3CharacterId.Sel, "赛尔", 142, -1,
                144, -1, 145, -1, 146, 147, 200, 45, 2, 20, 4, 40),
            new R3CharacterDef(
                R3CharacterId.Lia, "莉娅", 152, -1,
                154, -1, 155, -1, 156, 157, 200, 36, 1, 20, 1, 30),
            new R3CharacterDef(
                R3CharacterId.Maris, "玛丽斯", 163, -1,
                165, -1, 166, -1, 167, 168, 200, 50, 3, 30, 6, 20),
            new R3CharacterDef(
                R3CharacterId.Mili, "美莉", 174, -1,
                176, -1, 177, -1, 178, 179, 200, 48, 5, 20, 6, 30)
        };

        public static IList<R3CharacterDef> Characters
        {
            get { return Array.AsReadOnly(characterDefinitions); }
        }

        public static bool IsGameDirectory(string path)
        {
            if (String.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return false;
            return File.Exists(Path.Combine(path, GameExecutableName))
                && File.Exists(Path.Combine(path, PrimaryAldName));
        }

        public static List<R3SlotInfo> FindSlots(string gameDirectory)
        {
            if (!Directory.Exists(gameDirectory))
                return new List<R3SlotInfo>();

            string[] files = Directory.GetFiles(
                gameDirectory,
                "RANCE3S?.asd",
                SearchOption.TopDirectoryOnly);
            List<R3SlotInfo> result = new List<R3SlotInfo>();
            for (int index = 0; index < files.Length; index++)
            {
                string fileName = Path.GetFileName(files[index]);
                if (fileName.Length != 12 ||
                    !fileName.StartsWith(SlotPrefix, StringComparison.OrdinalIgnoreCase) ||
                    !fileName.EndsWith(SlotSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                char letter = Char.ToUpperInvariant(fileName[7]);
                if (letter < 'A' || letter > 'Z')
                    continue;

                FileInfo file = new FileInfo(files[index]);
                result.Add(new R3SlotInfo(
                    file.FullName,
                    file.Name,
                    letter - 'A',
                    letter,
                    file.Length,
                    file.LastWriteTime));
            }

            result.Sort(delegate(R3SlotInfo left, R3SlotInfo right)
            {
                return left.SlotIndex.CompareTo(right.SlotIndex);
            });
            return result;
        }

        public static R3LoadedValues Read(SaveContainer save)
        {
            if (save == null)
                throw new ArgumentNullException("save");
            EnsureRequiredFields(save);

            List<R3CharacterValues> characters = new List<R3CharacterValues>();
            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                R3CharacterDef definition = characterDefinitions[index];
                int? storedHpMax = definition.HpMaxVariable >= 0
                    ? (int?)save.GetValue(0, definition.HpMaxVariable)
                    : null;
                int? storedSpMax = definition.SpMaxVariable >= 0
                    ? (int?)save.GetValue(0, definition.SpMaxVariable)
                    : null;
                characters.Add(new R3CharacterValues(
                    definition,
                    save.GetValue(0, definition.LevelVariable),
                    save.GetValue(0, definition.ExpVariable),
                    save.GetValue(0, definition.HpVariable),
                    save.GetValue(0, definition.SpVariable),
                    storedHpMax,
                    storedSpMax,
                    ReadPresence(save, definition)));
            }

            return new R3LoadedValues(
                save.GetValue(0, Money),
                save.GetValue(0, HealingHerb),
                characters.AsReadOnly());
        }

        public static R3CharacterDef GetCharacterDefinition(R3CharacterId id)
        {
            return characterDefinitions[(int)id];
        }

        public static R3CharacterValues GetCharacter(R3LoadedValues loaded, R3CharacterId id)
        {
            if (loaded == null)
                throw new ArgumentNullException("loaded");
            return loaded.Characters[(int)id];
        }

        public static int GetRanceHpMax(int level)
        {
            long calculated = characterDefinitions[0].CalculateHpMax(level);
            return calculated > MaxUInt16 ? MaxUInt16 : (int)calculated;
        }

        public static List<R3FieldChange> BuildChanges(
            R3LoadedValues original,
            int money,
            int healingHerb,
            int ranceHp)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            List<R3CharacterDraft> drafts = CreateOriginalDrafts(original);
            drafts[0].Hp = ranceHp;
            return BuildAllChanges(original, money, healingHerb, drafts);
        }

        public static List<R3CharacterDraft> CreateOriginalDrafts(R3LoadedValues loaded)
        {
            if (loaded == null)
                throw new ArgumentNullException("loaded");
            List<R3CharacterDraft> drafts = new List<R3CharacterDraft>();
            for (int index = 0; index < loaded.Characters.Count; index++)
                drafts.Add(loaded.Characters[index].ToDraft());
            return drafts;
        }

        public static List<R3FieldChange> BuildAllChanges(
            R3LoadedValues original,
            int money,
            int healingHerb,
            IList<R3CharacterDraft> characterDrafts)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (characterDrafts == null)
                throw new ArgumentNullException("characterDrafts");
            if (characterDrafts.Count != characterDefinitions.Length)
                throw new ArgumentException("角色草稿数量与角色清单不一致。", "characterDrafts");

            List<R3FieldChange> changes = BuildBaseChanges(original, money, healingHerb);
            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                List<R3FieldChange> characterChanges = BuildCharacterChanges(
                    original.Characters[index],
                    characterDrafts[index]);
                changes.AddRange(characterChanges);
            }
            return changes;
        }

        public static List<R3FieldChange> BuildCharacterChanges(
            R3CharacterValues original,
            R3CharacterDraft draft)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (draft == null)
                throw new ArgumentNullException("draft");

            ValidateDraft(original, draft);
            R3CharacterDef definition = original.Definition;
            long calculatedHpMax = definition.CalculateHpMax(draft.Level);
            long calculatedSpMax = definition.CalculateSpMax(draft.Level);
            int characterIndex = (int)definition.Id;
            List<R3FieldChange> changes = new List<R3FieldChange>();

            int storedHpMax = 0;
            int storedSpMax = 0;
            bool storeMaxima = definition.HasStoredMaxima;
            if (storeMaxima)
            {
                storedHpMax = draft.StoredHpMax.HasValue
                    ? draft.StoredHpMax.Value
                    : original.StoredHpMax.Value;
                storedSpMax = draft.StoredSpMax.HasValue
                    ? draft.StoredSpMax.Value
                    : original.StoredSpMax.Value;
                ValidateRawValue(storedHpMax, definition.Name + " HP 显示上限");
                ValidateRawValue(storedSpMax, definition.Name + " SP 显示上限");
            }

            string overLimitWarning = definition.TalentLevelLimit > 0 &&
                draft.Level > definition.TalentLevelLimit
                ? String.Format(
                    "当前等级超过原版才能限界 {0}；成长助手不会继续处理该角色。",
                    definition.TalentLevelLimit)
                : String.Empty;
            if (calculatedHpMax > MaxUInt16 || calculatedSpMax > MaxUInt16)
            {
                overLimitWarning = AppendWarning(
                    overLimitWarning,
                    String.Format(
                        "按当前等级计算的 HP/SP 上限为 {0}/{1}，超过 16 位存储范围；原版继续升级可能发生回绕。",
                        calculatedHpMax,
                        calculatedSpMax));
            }

            if (draft.Level != original.Level)
            {
                string warning = overLimitWarning;
                if (storeMaxima &&
                    (storedHpMax != calculatedHpMax || storedSpMax != calculatedSpMax))
                {
                    warning = AppendWarning(
                        warning,
                        String.Format(
                            "已存储显示上限仍为 HP {0} / SP {1}，按等级计算为 HP {2} / SP {3}；只有成长助手会同步显示值。",
                            storedHpMax,
                            storedSpMax,
                            calculatedHpMax,
                            calculatedSpMax));
                }
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterLevel,
                    definition.LevelVariable,
                    "等级",
                    original.Level,
                    draft.Level,
                    warning));
            }

            if (draft.Exp != original.Exp)
            {
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterExp,
                    definition.ExpVariable,
                    "经验",
                    original.Exp,
                    draft.Exp,
                    overLimitWarning));
            }

            if (draft.Hp != original.Hp)
            {
                string warning = overLimitWarning;
                if (draft.Hp == 0)
                    warning = AppendWarning(warning, "HP 设为 0 可能表示无法战斗，请确认这是预期状态。");
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterHp,
                    definition.HpVariable,
                    "当前 HP",
                    original.Hp,
                    draft.Hp,
                    warning));
            }

            if (draft.Sp != original.Sp)
            {
                string warning = overLimitWarning;
                if (draft.Sp == 0)
                    warning = AppendWarning(warning, "SP 设为 0 可能无法使用技能，请确认这是预期状态。");
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterSp,
                    definition.SpVariable,
                    "当前 SP",
                    original.Sp,
                    draft.Sp,
                    warning));
            }

            if (storeMaxima)
            {
                string maxWarning = String.Empty;
                if (storedHpMax != calculatedHpMax || storedSpMax != calculatedSpMax)
                {
                    maxWarning = String.Format(
                        "按当前等级计算应为 HP {0} / SP {1}；战斗实际值按等级计算。",
                        calculatedHpMax,
                        calculatedSpMax);
                }

                if (storedHpMax != original.StoredHpMax.Value)
                {
                    changes.Add(CreateCharacterChange(
                        original,
                        draft,
                        characterIndex,
                        R3FieldId.CharacterHpDisplayMax,
                        definition.HpMaxVariable,
                        "HP 上限/显示值",
                        original.StoredHpMax.Value,
                        storedHpMax,
                        maxWarning));
                }

                if (storedSpMax != original.StoredSpMax.Value)
                {
                    changes.Add(CreateCharacterChange(
                        original,
                        draft,
                        characterIndex,
                        R3FieldId.CharacterSpDisplayMax,
                        definition.SpMaxVariable,
                        "SP 上限/显示值",
                        original.StoredSpMax.Value,
                        storedSpMax,
                        maxWarning));
                }
            }

            return changes;
        }

        public static R3GrowthResult ApplyLevelUp(
            R3CharacterValues original,
            R3CharacterDraft current,
            int targetLevel)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (current == null)
                throw new ArgumentNullException("current");
            if (targetLevel < 0 || targetLevel > MaxUInt16)
                throw new ArgumentOutOfRangeException("targetLevel", "目标等级必须位于 0 到 65535。");

            ValidateDraft(original, current);
            R3CharacterDef definition = original.Definition;
            EnsureGrowthAvailable(original, current);
            if (targetLevel <= current.Level)
                throw new InvalidOperationException("目标等级必须高于当前等级。");
            if (targetLevel > definition.MaximumGrowthLevel)
            {
                if (definition.TalentLevelLimit > 0 &&
                    targetLevel > definition.TalentLevelLimit)
                {
                    throw new InvalidOperationException(String.Format(
                        "{0} 的才能限界为 {1}，不能升到等级 {2}。",
                        definition.Name,
                        definition.TalentLevelLimit,
                        targetLevel));
                }
                throw new InvalidOperationException(String.Format(
                    "{0} 升到等级 {1} 时，HP/SP 上限会超过 16 位存储范围。",
                    definition.Name,
                    targetLevel));
            }

            long totalCost = 0;
            for (int level = current.Level; level < targetLevel; level++)
            {
                long cost = definition.CalculateUpgradeCost(level);
                if (cost > MaxUInt16)
                {
                    throw new InvalidOperationException(String.Format(
                        "等级 {0} 升到下一级需要经验 {1}，超过 16 位经验存储上限。",
                        level,
                        cost));
                }
                totalCost = checked(totalCost + cost);
            }

            if (totalCost > current.Exp)
            {
                throw new InvalidOperationException(String.Format(
                    "从等级 {0} 升到 {1} 需要累计经验 {2}，当前只有 {3}，还差 {4}。",
                    current.Level,
                    targetLevel,
                    totalCost,
                    current.Exp,
                    totalCost - current.Exp));
            }

            long hpMax = definition.CalculateHpMax(targetLevel);
            long spMax = definition.CalculateSpMax(targetLevel);
            if (hpMax > MaxUInt16 || spMax > MaxUInt16)
            {
                throw new InvalidOperationException(String.Format(
                    "{0} 升到等级 {1} 时，HP/SP 上限会超过 16 位存储范围。",
                    definition.Name,
                    targetLevel));
            }

            R3CharacterDraft resultDraft = current.Clone();
            resultDraft.Level = targetLevel;
            resultDraft.Exp = checked((int)(current.Exp - totalCost));
            resultDraft.Hp = (int)hpMax;
            resultDraft.Sp = (int)spMax;
            if (definition.HasStoredMaxima)
            {
                resultDraft.StoredHpMax = (int)hpMax;
                resultDraft.StoredSpMax = (int)spMax;
            }

            string message = String.Format(
                "{0}：等级 {1} → {2}，消耗经验 {3}，剩余经验 {4}；HP/SP 已填入新等级上限。",
                definition.Name,
                current.Level,
                targetLevel,
                totalCost,
                resultDraft.Exp);
            return new R3GrowthResult(
                resultDraft,
                true,
                message,
                targetLevel - current.Level,
                totalCost);
        }

        public static R3GrowthResult FillNextLevelExperience(
            R3CharacterValues original,
            R3CharacterDraft current)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (current == null)
                throw new ArgumentNullException("current");

            ValidateDraft(original, current);
            R3CharacterDef definition = original.Definition;
            EnsureGrowthAvailable(original, current);
            long cost = definition.CalculateUpgradeCost(current.Level);
            if (cost > MaxUInt16)
            {
                throw new InvalidOperationException(String.Format(
                    "等级 {0} 升到下一级需要经验 {1}，超过 16 位经验存储上限。",
                    current.Level,
                    cost));
            }

            if (current.Exp >= cost)
            {
                return new R3GrowthResult(
                    current.Clone(),
                    false,
                    String.Format(
                        "{0} 当前经验 {1} 已足够升到下一级（需要 {2}），未改动。",
                        definition.Name,
                        current.Exp,
                        cost),
                    0,
                    0);
            }

            R3CharacterDraft resultDraft = current.Clone();
            resultDraft.Exp = (int)cost;
            return new R3GrowthResult(
                resultDraft,
                true,
                String.Format(
                    "{0}：经验 {1} → {2}（补足到当前等级 {3} 的下一级需求）。",
                    definition.Name,
                    current.Exp,
                    cost,
                    current.Level),
                0,
                0);
        }

        public static SaveContainer ApplyChanges(
            byte[] originalBytes,
            IList<R3FieldChange> changes)
        {
            if (originalBytes == null)
                throw new ArgumentNullException("originalBytes");
            if (changes == null)
                throw new ArgumentNullException("changes");

            SaveContainer target = SaveContainer.FromBytes(originalBytes);
            EnsureRequiredFields(target);
            HashSet<int> targets = new HashSet<int>();
            for (int index = 0; index < changes.Count; index++)
            {
                R3FieldChange change = changes[index];
                if (change == null)
                    throw new ArgumentException("变更列表中包含空项。", "changes");
                ValidateRawValue(change.NewValue, change.Name);
                if (change.VariableIndex < 0 || change.VariableIndex > MaxUInt16)
                    throw new InvalidDataException("变更包含无效变量索引。");
                if (!targets.Add(change.VariableIndex))
                    throw new InvalidDataException("同一变量在变更列表中出现了多次。");

                int currentValue = target.GetValue(0, change.VariableIndex);
                if (currentValue != change.OldValue)
                {
                    throw new InvalidDataException(String.Format(
                        "{0} 的原值 {1} 与当前存档值 {2} 不一致。",
                        change.Name,
                        change.OldValue,
                        currentValue));
                }
            }

            for (int index = 0; index < changes.Count; index++)
            {
                R3FieldChange change = changes[index];
                target.SetValue(0, change.VariableIndex, change.NewValue);
            }
            return target;
        }

        public static string GetKnownLabel(int variableIndex)
        {
            switch (variableIndex)
            {
                case Money:
                    return "金钱";
                case HealingHerb:
                    return "世色癌";
                case R3Progress.MapVariable:
                    return "地图编号（只读）";
                case R3Progress.StageVariable:
                    return "剧情阶段汇总（只读）";
            }

            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                R3CharacterDef definition = characterDefinitions[index];
                if (variableIndex == definition.PresenceVariable ||
                    variableIndex == definition.FollowPresenceVariable)
                    return definition.Name + "：入队/存在标记";
                if (variableIndex == definition.LevelVariable)
                    return definition.Name + "：等级";
                if (variableIndex == definition.ExpVariable)
                    return definition.Name + "：经验";
                if (variableIndex == definition.HpVariable)
                    return definition.Name + "：当前 HP";
                if (variableIndex == definition.HpMaxVariable)
                    return definition.Name + "：HP 上限/显示值";
                if (variableIndex == definition.SpVariable)
                    return definition.Name + "：当前 SP";
                if (variableIndex == definition.SpMaxVariable)
                    return definition.Name + "：SP 上限/显示值";
            }
            return String.Empty;
        }

        private static List<R3FieldChange> BuildBaseChanges(
            R3LoadedValues original,
            int money,
            int healingHerb)
        {
            ValidateRawValue(money, "金钱");
            ValidateRawValue(healingHerb, "世色癌数量");

            List<R3FieldChange> changes = new List<R3FieldChange>();
            if (money != original.Money)
            {
                string warning = money > 60000
                    ? "金钱接近 16 位上限，继续相加可能发生回绕。"
                    : String.Empty;
                changes.Add(new R3FieldChange(
                    R3FieldId.Money,
                    -1,
                    Money,
                    "金钱 VAR93",
                    original.Money,
                    money,
                    warning));
            }

            if (healingHerb != original.HealingHerb)
            {
                string warning = healingHerb > 30
                    ? "数量超过商店判断阈值 30；游戏不会继续出售，且极端值可能使后续逻辑异常。"
                    : String.Empty;
                changes.Add(new R3FieldChange(
                    R3FieldId.HealingHerb,
                    -1,
                    HealingHerb,
                    "世色癌 VAR190",
                    original.HealingHerb,
                    healingHerb,
                    warning));
            }
            return changes;
        }

        private static R3FieldChange CreateCharacterChange(
            R3CharacterValues original,
            R3CharacterDraft draft,
            int characterIndex,
            R3FieldId field,
            int variableIndex,
            string fieldName,
            int oldValue,
            int newValue,
            string warning)
        {
            return new R3FieldChange(
                field,
                characterIndex,
                variableIndex,
                String.Format(
                    "{0}：{1} VAR{2}",
                    original.Definition.Name,
                    fieldName,
                    variableIndex),
                oldValue,
                newValue,
                warning);
        }

        private static void ValidateDraft(
            R3CharacterValues original,
            R3CharacterDraft draft)
        {
            R3CharacterDef definition = original.Definition;
            ValidateRawValue(draft.Level, definition.Name + "等级");
            ValidateRawValue(draft.Exp, definition.Name + "经验");
            ValidateRawValue(draft.Hp, definition.Name + "当前 HP");
            ValidateRawValue(draft.Sp, definition.Name + "当前 SP");
            if (draft.StoredHpMax.HasValue)
                ValidateRawValue(draft.StoredHpMax.Value, definition.Name + " HP 显示上限");
            if (draft.StoredSpMax.HasValue)
                ValidateRawValue(draft.StoredSpMax.Value, definition.Name + " SP 显示上限");

            long hpMax = definition.CalculateHpMax(draft.Level);
            long spMax = definition.CalculateSpMax(draft.Level);
            if (draft.Hp > hpMax)
            {
                throw new InvalidDataException(String.Format(
                    "{0} 当前 HP {1} 不能超过按等级 {2} 计算的上限 {3}。",
                    definition.Name,
                    draft.Hp,
                    draft.Level,
                    hpMax));
            }
            if (draft.Sp > spMax)
            {
                throw new InvalidDataException(String.Format(
                    "{0} 当前 SP {1} 不能超过按等级 {2} 计算的上限 {3}。",
                    definition.Name,
                    draft.Sp,
                    draft.Level,
                    spMax));
            }
        }

        private static void EnsureGrowthAvailable(
            R3CharacterValues original,
            R3CharacterDraft current)
        {
            R3CharacterDef definition = original.Definition;
            if (!original.IsPresent)
            {
                throw new InvalidOperationException(String.Format(
                    "{0} 当前未入队，原版升级脚本不会处理该角色。",
                    definition.Name));
            }
            if (current.Level >= definition.MaximumGrowthLevel)
            {
                if (definition.TalentLevelLimit > 0 &&
                    current.Level >= definition.TalentLevelLimit)
                {
                    throw new InvalidOperationException(String.Format(
                        "{0} 已达到才能限界 {1}。",
                        definition.Name,
                        definition.TalentLevelLimit));
                }
                throw new InvalidOperationException(String.Format(
                    "{0} 已达到可用的最高等级 {1}。",
                    definition.Name,
                    definition.MaximumGrowthLevel));
            }
        }

        private static bool ReadPresence(SaveContainer save, R3CharacterDef definition)
        {
            if (definition.PresenceVariable >= 0)
                return save.GetValue(0, definition.PresenceVariable) != 0;
            if (definition.FollowPresenceVariable >= 0)
                return save.GetValue(0, definition.FollowPresenceVariable) != 0;
            return false;
        }

        private static void EnsureRequiredFields(SaveContainer save)
        {
            SavePageInfo page;
            if (!save.TryGetPage(0, out page))
                throw new InvalidDataException("存档中没有第 0 页数值变量。");

            int requiredMaximum = Math.Max(Money, HealingHerb);
            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                R3CharacterDef definition = characterDefinitions[index];
                requiredMaximum = Math.Max(requiredMaximum, definition.PresenceVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.FollowPresenceVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.HpVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.HpMaxVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.SpVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.SpMaxVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.ExpVariable);
                requiredMaximum = Math.Max(requiredMaximum, definition.LevelVariable);
            }
            if (page.ValueCount <= requiredMaximum)
                throw new InvalidDataException("第 0 页容量不足以包含已确认字段。");
        }

        private static string AppendWarning(string existing, string addition)
        {
            if (String.IsNullOrEmpty(existing))
                return addition;
            if (String.IsNullOrEmpty(addition))
                return existing;
            return existing + " " + addition;
        }

        private static void ValidateRawValue(int value, string name)
        {
            if (value < 0 || value > MaxUInt16)
                throw new ArgumentOutOfRangeException(
                    name,
                    name + "必须位于 0 到 65535。");
        }
    }
}
