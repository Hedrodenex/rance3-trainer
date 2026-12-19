using System;
using System.Collections.Generic;
using System.IO;
using R3Trainer.Core;

namespace R3Trainer.Rance3
{
    public enum R3FieldId
    {
        Money,
        Consumable,
        Setting,
        StoryItem,
        AdvancedVariable,
        CharacterLevel,
        CharacterExp,
        CharacterHp,
        CharacterSp,
        CharacterHpDisplayMax,
        CharacterSpDisplayMax,
        CharacterWeapon,
        CharacterWeaponPower,
        CharacterWeaponSpCost,
        CharacterArmor,
        CharacterArmorDefense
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
        public int WeaponVariable { get; private set; }
        public int WeaponPowerVariable { get; private set; }
        public int WeaponSpCostVariable { get; private set; }
        public int ArmorVariable { get; private set; }
        public int ArmorDefenseVariable { get; private set; }
        public int ShieldVariable { get; private set; }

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
            int spBase,
            int weaponVariable,
            int weaponPowerVariable,
            int weaponSpCostVariable,
            int armorVariable,
            int armorDefenseVariable,
            int shieldVariable)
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
            WeaponVariable = weaponVariable;
            WeaponPowerVariable = weaponPowerVariable;
            WeaponSpCostVariable = weaponSpCostVariable;
            ArmorVariable = armorVariable;
            ArmorDefenseVariable = armorDefenseVariable;
            ShieldVariable = shieldVariable;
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

        public bool HasWeaponSpCost
        {
            get { return WeaponSpCostVariable >= 0; }
        }

        public bool HasShield
        {
            get { return ShieldVariable >= 0; }
        }

        public string WeaponPowerName
        {
            get { return HasWeaponSpCost ? "攻击力" : "魔法力"; }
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
        public int WeaponId { get; private set; }
        public int WeaponPower { get; private set; }
        public int? WeaponSpCost { get; private set; }
        public int ArmorId { get; private set; }
        public int ArmorDefense { get; private set; }
        public int? ShieldId { get; private set; }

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
            bool isPresent,
            int weaponId,
            int weaponPower,
            int? weaponSpCost,
            int armorId,
            int armorDefense,
            int? shieldId)
        {
            Definition = definition;
            Level = level;
            Exp = exp;
            Hp = hp;
            Sp = sp;
            StoredHpMax = storedHpMax;
            StoredSpMax = storedSpMax;
            IsPresent = isPresent;
            WeaponId = weaponId;
            WeaponPower = weaponPower;
            WeaponSpCost = weaponSpCost;
            ArmorId = armorId;
            ArmorDefense = armorDefense;
            ShieldId = shieldId;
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
        public int WeaponId { get; set; }
        public int WeaponPower { get; set; }
        public int? WeaponSpCost { get; set; }
        public int ArmorId { get; set; }
        public int ArmorDefense { get; set; }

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
                StoredSpMax = values.StoredSpMax,
                WeaponId = values.WeaponId,
                WeaponPower = values.WeaponPower,
                WeaponSpCost = values.WeaponSpCost,
                ArmorId = values.ArmorId,
                ArmorDefense = values.ArmorDefense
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
                StoredSpMax = StoredSpMax,
                WeaponId = WeaponId,
                WeaponPower = WeaponPower,
                WeaponSpCost = WeaponSpCost,
                ArmorId = ArmorId,
                ArmorDefense = ArmorDefense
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
        public IList<int> Items { get; private set; }
        public IList<int> Settings { get; private set; }
        public IList<int> StoryItems { get; private set; }
        public int PageZeroValueCount { get; private set; }
        public IList<R3CharacterValues> Characters { get; private set; }

        public int HealingHerb
        {
            get { return Items[R3ItemCatalog.HealingHerbIndex]; }
        }

        public int RanceHp { get { return Characters[0].Hp; } }
        public int RanceLevel { get { return Characters[0].Level; } }
        public int RanceHpMax { get { return (int)Characters[0].CalculatedHpMax; } }

        internal R3LoadedValues(
            int money,
            IList<int> items,
            IList<int> settings,
            IList<int> storyItems,
            int pageZeroValueCount,
            IList<R3CharacterValues> characters)
        {
            Money = money;
            Items = items;
            Settings = settings;
            StoryItems = storyItems;
            PageZeroValueCount = pageZeroValueCount;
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
        public const int HealingHerb = R3ItemCatalog.HealingHerbVariable;
        public const int MaxUInt16 = 65535;
        public const string GameExecutableName = "RANCE3.exe";
        public const string PrimaryAldName = "RANCE3SA.ALD";

        private const string SlotPrefix = "RANCE3S";
        private const string SlotSuffix = ".asd";

        private static readonly R3CharacterDef[] characterDefinitions =
        {
            new R3CharacterDef(
                R3CharacterId.Rance, "兰斯", 94, -1,
                95, 96, 97, 98, 99, 100, 200, 0, 5, 20, 6, 30,
                101, 102, 103, 104, 105, 106),
            new R3CharacterDef(
                R3CharacterId.Cielle, "希露", -1, 94,
                107, 108, 109, 110, 111, 112, 250, 0, 2, 14, 6, 30,
                113, 114, -1, 115, 116, -1),
            new R3CharacterDef(
                R3CharacterId.Kanami, "加奈美", 117, -1,
                119, -1, 120, -1, 121, 122, 300, 42, 3, 20, 15, 50,
                123, 124, 125, 126, 127, -1),
            new R3CharacterDef(
                R3CharacterId.Shizuka, "志津香", 132, -1,
                134, -1, 135, -1, 136, 137, 250, 60, 2, 14, 6, 30,
                138, 139, -1, 140, 141, -1),
            new R3CharacterDef(
                R3CharacterId.Sel, "赛尔", 142, -1,
                144, -1, 145, -1, 146, 147, 200, 45, 2, 20, 4, 40,
                148, 149, -1, 150, 151, -1),
            new R3CharacterDef(
                R3CharacterId.Lia, "莉娅", 152, -1,
                154, -1, 155, -1, 156, 157, 200, 36, 1, 20, 1, 30,
                158, 159, 160, 161, 162, -1),
            new R3CharacterDef(
                R3CharacterId.Maris, "玛丽斯", 163, -1,
                165, -1, 166, -1, 167, 168, 200, 50, 3, 30, 6, 20,
                169, 170, 171, 172, 173, -1),
            new R3CharacterDef(
                R3CharacterId.Mili, "美莉", 174, -1,
                176, -1, 177, -1, 178, 179, 200, 48, 5, 20, 6, 30,
                180, 181, 182, 183, 184, -1)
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
            ValidateRequiredFields(save);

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
                int? weaponSpCost = definition.HasWeaponSpCost
                    ? (int?)save.GetValue(0, definition.WeaponSpCostVariable)
                    : null;
                int? shieldId = definition.HasShield
                    ? (int?)save.GetValue(0, definition.ShieldVariable)
                    : null;
                characters.Add(new R3CharacterValues(
                    definition,
                    save.GetValue(0, definition.LevelVariable),
                    save.GetValue(0, definition.ExpVariable),
                    save.GetValue(0, definition.HpVariable),
                    save.GetValue(0, definition.SpVariable),
                    storedHpMax,
                    storedSpMax,
                    ReadPresence(save, definition),
                    save.GetValue(0, definition.WeaponVariable),
                    save.GetValue(0, definition.WeaponPowerVariable),
                    weaponSpCost,
                    save.GetValue(0, definition.ArmorVariable),
                    save.GetValue(0, definition.ArmorDefenseVariable),
                    shieldId));
            }

            List<int> items = new List<int>();
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
                items.Add(save.GetValue(0, R3ItemCatalog.Items[index].VariableIndex));
            List<int> settings = new List<int>();
            for (int index = 0; index < R3SettingCatalog.Settings.Count; index++)
                settings.Add(save.GetValue(0, R3SettingCatalog.Settings[index].VariableIndex));
            List<int> storyItems = new List<int>();
            for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
                storyItems.Add(save.GetValue(0, R3StoryItemCatalog.Fields[index].VariableIndex));
            SavePageInfo pageZero;
            if (!save.TryGetPage(0, out pageZero))
                throw new InvalidDataException("存档中没有第 0 页数值变量。");

            return new R3LoadedValues(
                save.GetValue(0, Money),
                items.AsReadOnly(),
                settings.AsReadOnly(),
                storyItems.AsReadOnly(),
                pageZero.ValueCount,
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
            List<int> items = new List<int>(original.Items);
            items[R3ItemCatalog.HealingHerbIndex] = healingHerb;
            return BuildAllChanges(
                original,
                money,
                items,
                new List<int>(original.Settings),
                new List<int>(original.StoryItems),
                characterDrafts);
        }

        public static List<R3FieldChange> BuildAllChanges(
            R3LoadedValues original,
            int money,
            IList<int> itemDrafts,
            IList<int> settingDrafts,
            IList<R3CharacterDraft> characterDrafts)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            return BuildAllChanges(
                original,
                money,
                itemDrafts,
                settingDrafts,
                new List<int>(original.StoryItems),
                characterDrafts);
        }

        public static List<R3FieldChange> BuildAllChanges(
            R3LoadedValues original,
            int money,
            IList<int> itemDrafts,
            IList<int> settingDrafts,
            IList<int> storyDrafts,
            IList<R3CharacterDraft> characterDrafts)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (itemDrafts == null)
                throw new ArgumentNullException("itemDrafts");
            if (settingDrafts == null)
                throw new ArgumentNullException("settingDrafts");
            if (storyDrafts == null)
                throw new ArgumentNullException("storyDrafts");
            if (characterDrafts == null)
                throw new ArgumentNullException("characterDrafts");
            if (characterDrafts.Count != characterDefinitions.Length)
                throw new ArgumentException("角色草稿数量与角色清单不一致。", "characterDrafts");
            if (itemDrafts.Count != R3ItemCatalog.Items.Count)
                throw new ArgumentException("物品草稿数量与物品清单不一致。", "itemDrafts");
            if (settingDrafts.Count != R3SettingCatalog.Settings.Count)
                throw new ArgumentException("设置草稿数量与设置清单不一致。", "settingDrafts");
            if (storyDrafts.Count != R3StoryItemCatalog.Fields.Count)
                throw new ArgumentException("剧情物品草稿数量与清单不一致。", "storyDrafts");

            List<R3FieldChange> changes = BuildMoneyChanges(original, money);
            changes.AddRange(BuildItemChanges(original, itemDrafts));
            changes.AddRange(BuildSettingChanges(original, settingDrafts));
            changes.AddRange(BuildStoryItemChanges(original, storyDrafts));
            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                List<R3FieldChange> characterChanges = BuildCharacterChanges(
                    original.Characters[index],
                    characterDrafts[index]);
                changes.AddRange(characterChanges);
            }
            return changes;
        }

        public static R3FieldChange BuildAdvancedVariableChange(
            SaveContainer original,
            int variableIndex,
            int newValue,
            IList<R3FieldChange> existingChanges)
        {
            if (original == null)
                throw new ArgumentNullException("original");
            if (existingChanges == null)
                throw new ArgumentNullException("existingChanges");
            SavePageInfo page;
            if (!original.TryGetPage(0, out page))
                throw new InvalidDataException("存档中没有第 0 页数值变量。");
            if (variableIndex < 0 || variableIndex >= page.ValueCount)
            {
                throw new ArgumentOutOfRangeException(
                    "variableIndex",
                    String.Format(
                        "变量索引必须位于 0 到 {0}。",
                        page.ValueCount - 1));
            }
            ValidateRawValue(newValue, "高级变量新值");
            for (int index = 0; index < existingChanges.Count; index++)
            {
                if (existingChanges[index] != null &&
                    existingChanges[index].VariableIndex == variableIndex)
                {
                    throw new InvalidDataException(String.Format(
                        "VAR{0} 已在普通页面中编辑，不能同时在高级变量页修改。",
                        variableIndex));
                }
            }

            int oldValue = original.GetValue(0, variableIndex);
            if (oldValue == newValue)
                return null;

            string knownLabel = GetKnownLabel(variableIndex);
            string warning = knownLabel.Length > 0
                ? String.Format(
                    "该变量已有已确认含义（{0}）；通过高级变量写入可能覆盖普通页面管理或剧情状态，请确认。",
                    knownLabel)
                : "该变量没有已核实的脚本语义；写入未知变量可能破坏进度或存档逻辑。";
            R3StoryFieldDef storyItem =
                R3StoryItemCatalog.FindByVariable(variableIndex);
            if (storyItem != null && storyItem.IsRisky)
            {
                warning = AppendWarning(
                    warning,
                    "剧情物品风险：" + storyItem.Explanation);
            }
            return new R3FieldChange(
                R3FieldId.AdvancedVariable,
                -1,
                variableIndex,
                String.Format(
                    "高级变量 VAR{0}{1}",
                    variableIndex,
                    knownLabel.Length > 0 ? " · " + knownLabel : String.Empty),
                oldValue,
                newValue,
                warning);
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

            AppendEquipmentChanges(
                original,
                draft,
                definition,
                characterIndex,
                changes);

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
            ValidateRequiredFields(target);
            SavePageInfo pageZero;
            if (!target.TryGetPage(0, out pageZero))
                throw new InvalidDataException("存档中没有第 0 页数值变量。");
            HashSet<int> targets = new HashSet<int>();
            for (int index = 0; index < changes.Count; index++)
            {
                R3FieldChange change = changes[index];
                if (change == null)
                    throw new ArgumentException("变更列表中包含空项。", "changes");
                ValidateRawValue(change.NewValue, change.Name);
                if (change.VariableIndex < 0 ||
                    change.VariableIndex >= pageZero.ValueCount)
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
                case R3Progress.MapVariable:
                    return "地图编号（只读）";
                case R3Progress.StageVariable:
                    return "剧情阶段汇总（只读）";
            }

            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                R3ItemDef item = R3ItemCatalog.Items[index];
                if (variableIndex == item.VariableIndex)
                    return "物品：" + item.Name;
            }
            for (int index = 0; index < R3SettingCatalog.Settings.Count; index++)
            {
                R3SettingDef setting = R3SettingCatalog.Settings[index];
                if (variableIndex == setting.VariableIndex)
                {
                    return String.Format(
                        "设置：{0}（{1}）",
                        setting.Name,
                        setting.KindLabel);
                }
            }
            for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
            {
                R3StoryFieldDef storyItem = R3StoryItemCatalog.Fields[index];
                if (variableIndex == storyItem.VariableIndex)
                    return "剧情物品：" + storyItem.Name;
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
                if (variableIndex == definition.WeaponVariable)
                    return definition.Name + "：武器编号";
                if (variableIndex == definition.WeaponPowerVariable)
                    return definition.Name + "：" + definition.WeaponPowerName;
                if (definition.HasWeaponSpCost &&
                    variableIndex == definition.WeaponSpCostVariable)
                    return definition.Name + "：必要气力";
                if (variableIndex == definition.ArmorVariable)
                    return definition.Name + "：防具编号";
                if (variableIndex == definition.ArmorDefenseVariable)
                    return definition.Name + "：防御力";
                if (definition.HasShield &&
                    variableIndex == definition.ShieldVariable)
                    return definition.Name + "：盾牌（只读）";
            }
            return String.Empty;
        }

        private static List<R3FieldChange> BuildMoneyChanges(
            R3LoadedValues original,
            int money)
        {
            ValidateRawValue(money, "金钱");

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
            return changes;
        }

        private static List<R3FieldChange> BuildItemChanges(
            R3LoadedValues original,
            IList<int> itemDrafts)
        {
            List<R3FieldChange> changes = new List<R3FieldChange>();
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                R3ItemDef definition = R3ItemCatalog.Items[index];
                int value = itemDrafts[index];
                ValidateRawValue(value, definition.Name + "数量");
                int oldValue = original.Items[index];
                if (value == oldValue)
                    continue;

                string warning = String.Empty;
                if (definition.ShopThreshold > 0 && value > definition.ShopThreshold)
                {
                    warning = String.Format(
                        "数量超过商店判断阈值 {0}；游戏不会继续出售，且极端值可能使后续逻辑异常。",
                        definition.ShopThreshold);
                }
                if (definition.IsBooleanFlag && value != 0 && value != 1)
                {
                    warning = AppendWarning(
                        warning,
                        "原版只把 1 认作持有；其他原始值会原样保存，但游戏内不会按正常道具显示。");
                }
                if (definition.VariableIndex == 258)
                {
                    warning = AppendWarning(
                        warning,
                        "等级露水直接增加游戏内等级，走独立机制，不等同于成长助手。");
                }
                changes.Add(new R3FieldChange(
                    R3FieldId.Consumable,
                    -1,
                    definition.VariableIndex,
                    String.Format("{0} VAR{1}", definition.Name, definition.VariableIndex),
                    oldValue,
                    value,
                    warning));
            }
            return changes;
        }

        private static List<R3FieldChange> BuildSettingChanges(
            R3LoadedValues original,
            IList<int> settingDrafts)
        {
            List<R3FieldChange> changes = new List<R3FieldChange>();
            for (int index = 0; index < R3SettingCatalog.Settings.Count; index++)
            {
                R3SettingDef definition = R3SettingCatalog.Settings[index];
                int value = settingDrafts[index];
                ValidateRawValue(value, definition.Name);
                int oldValue = original.Settings[index];
                if (value == oldValue)
                    continue;

                string warning = definition.HasOption(value)
                    ? String.Empty
                    : String.Format(
                        "{0} 不是该设置的标准选项；会原样写入，但游戏只识别标准值。",
                        value);
                changes.Add(new R3FieldChange(
                    R3FieldId.Setting,
                    -1,
                    definition.VariableIndex,
                    String.Format(
                        "{0} VAR{1}（{2}）",
                        definition.Name,
                        definition.VariableIndex,
                        definition.KindLabel),
                    oldValue,
                    value,
                    warning));
            }
            return changes;
        }

        private static List<R3FieldChange> BuildStoryItemChanges(
            R3LoadedValues original,
            IList<int> storyDrafts)
        {
            List<R3FieldChange> changes = new List<R3FieldChange>();
            for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
            {
                R3StoryFieldDef definition = R3StoryItemCatalog.Fields[index];
                int value = storyDrafts[index];
                ValidateRawValue(value, definition.Name);
                int oldValue = original.StoryItems[index];
                if (value == oldValue)
                    continue;

                string warning = String.Empty;
                if (!definition.HasOption(value))
                {
                    warning = AppendWarning(
                        warning,
                        String.Format(
                            "值 {0} 不在已核实选项范围内；会原样保存，但游戏可能按未知状态处理。",
                            value));
                }
                if (!definition.HasOption(oldValue))
                {
                    warning = AppendWarning(
                        warning,
                        String.Format(
                            "原值 {0} 不是标准选项；本次改动会覆盖该原值。",
                            oldValue));
                }
                if (definition.IsRisky)
                {
                    warning = AppendWarning(
                        warning,
                        "风险提示：" + definition.Explanation);
                }
                changes.Add(new R3FieldChange(
                    R3FieldId.StoryItem,
                    -1,
                    definition.VariableIndex,
                    String.Format(
                        "{0} VAR{1}",
                        definition.Name,
                        definition.VariableIndex),
                    oldValue,
                    value,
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
            ValidateRawValue(draft.WeaponId, definition.Name + "武器编号");
            ValidateRawValue(
                draft.WeaponPower,
                definition.Name + definition.WeaponPowerName);
            if (draft.WeaponSpCost.HasValue)
            {
                ValidateRawValue(
                    draft.WeaponSpCost.Value,
                    definition.Name + "必要气力");
            }
            ValidateRawValue(draft.ArmorId, definition.Name + "防具编号");
            ValidateRawValue(draft.ArmorDefense, definition.Name + "防御力");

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

        public static void ValidateRequiredFields(SaveContainer save)
        {
            if (save == null)
                throw new ArgumentNullException("save");

            SavePageInfo page;
            if (!save.TryGetPage(0, out page))
                throw new InvalidDataException("存档中没有第 0 页数值变量。");

            int requiredMaximum = Money;
            for (int index = 0; index < R3ItemCatalog.Items.Count; index++)
            {
                requiredMaximum = Math.Max(
                    requiredMaximum,
                    R3ItemCatalog.Items[index].VariableIndex);
            }
            for (int index = 0; index < R3SettingCatalog.Settings.Count; index++)
            {
                requiredMaximum = Math.Max(
                    requiredMaximum,
                    R3SettingCatalog.Settings[index].VariableIndex);
            }
            for (int index = 0; index < R3StoryItemCatalog.Fields.Count; index++)
            {
                requiredMaximum = Math.Max(
                    requiredMaximum,
                    R3StoryItemCatalog.Fields[index].VariableIndex);
            }
            for (int index = 0; index < characterDefinitions.Length; index++)
            {
                R3CharacterDef definition = characterDefinitions[index];
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.PresenceVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.FollowPresenceVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.HpVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.HpMaxVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.SpVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.SpMaxVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.ExpVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.LevelVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.WeaponVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.WeaponPowerVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.WeaponSpCostVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.ArmorVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.ArmorDefenseVariable);
                requiredMaximum = IncludeVariable(
                    requiredMaximum,
                    definition.ShieldVariable);
            }
            if (page.ValueCount <= requiredMaximum)
                throw new InvalidDataException("第 0 页容量不足以包含已确认字段。");
        }

        private static int IncludeVariable(int currentMaximum, int variableIndex)
        {
            if (variableIndex < 0)
                return currentMaximum;
            return Math.Max(currentMaximum, variableIndex);
        }

        private static void AppendEquipmentChanges(
            R3CharacterValues original,
            R3CharacterDraft draft,
            R3CharacterDef definition,
            int characterIndex,
            List<R3FieldChange> changes)
        {
            R3CharacterEquipmentCatalog catalog =
                R3EquipmentCatalog.Get(definition.Id);
            R3EquipmentOption weaponOption = draft.WeaponId == 0
                ? null
                : catalog.FindWeapon(draft.WeaponId);
            R3EquipmentOption armorOption = draft.ArmorId == 0
                ? null
                : catalog.FindArmor(draft.ArmorId);

            if (draft.WeaponId != original.WeaponId)
            {
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterWeapon,
                    definition.WeaponVariable,
                    "武器编号",
                    original.WeaponId,
                    draft.WeaponId,
                    BuildWeaponSelectionWarning(
                        definition,
                        draft.WeaponId,
                        weaponOption)));
            }

            if (draft.WeaponPower != original.WeaponPower)
            {
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterWeaponPower,
                    definition.WeaponPowerVariable,
                    definition.WeaponPowerName,
                    original.WeaponPower,
                    draft.WeaponPower,
                    BuildWeaponPowerWarning(
                        definition,
                        draft.WeaponId,
                        draft.WeaponPower,
                        weaponOption)));
            }

            if (definition.HasWeaponSpCost)
            {
                int draftSpCost = draft.WeaponSpCost.HasValue
                    ? draft.WeaponSpCost.Value
                    : original.WeaponSpCost.Value;
                if (draftSpCost != original.WeaponSpCost.Value)
                {
                    changes.Add(CreateCharacterChange(
                        original,
                        draft,
                        characterIndex,
                        R3FieldId.CharacterWeaponSpCost,
                        definition.WeaponSpCostVariable,
                        "必要气力",
                        original.WeaponSpCost.Value,
                        draftSpCost,
                        BuildWeaponSpCostWarning(
                            definition,
                            draft.WeaponId,
                            draftSpCost,
                            weaponOption)));
                }
            }

            if (draft.ArmorId != original.ArmorId)
            {
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterArmor,
                    definition.ArmorVariable,
                    "防具编号",
                    original.ArmorId,
                    draft.ArmorId,
                    BuildArmorSelectionWarning(
                        definition,
                        draft.ArmorId,
                        armorOption)));
            }

            if (draft.ArmorDefense != original.ArmorDefense)
            {
                changes.Add(CreateCharacterChange(
                    original,
                    draft,
                    characterIndex,
                    R3FieldId.CharacterArmorDefense,
                    definition.ArmorDefenseVariable,
                    "防御力",
                    original.ArmorDefense,
                    draft.ArmorDefense,
                    BuildArmorDefenseWarning(
                        definition,
                        draft.ArmorId,
                        draft.ArmorDefense,
                        armorOption)));
            }
        }

        private static string BuildWeaponSelectionWarning(
            R3CharacterDef definition,
            int weaponId,
            R3EquipmentOption option)
        {
            string warning = String.Empty;
            if (weaponId != 0 && option == null)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "未识别武器编号 {0}；脚本未核实该武器，按草稿值原样保存。",
                        weaponId));
            }
            if (option != null &&
                definition.HasWeaponSpCost &&
                !option.HasSpCost)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "武器“{0}”没有已确认的必要气力联动规则；选择时不会自动改写必要气力。",
                        option.Name));
            }
            if (definition.Id == R3CharacterId.Rance &&
                (weaponId == 7 || weaponId == 8))
            {
                warning = AppendWarning(
                    warning,
                    "该武器位于后期装备范围，可能影响剧情分支。");
            }
            return warning;
        }

        private static string BuildWeaponPowerWarning(
            R3CharacterDef definition,
            int weaponId,
            int weaponPower,
            R3EquipmentOption option)
        {
            string warning = String.Empty;
            if (weaponId != 0 && option == null)
            {
                warning = AppendWarning(
                    warning,
                    "武器编号未识别，没有已核实的派生值联动规则；按草稿值原样保存。");
            }
            else if (option != null && weaponPower != option.Power)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "武器“{0}”（编号 {1}）的已核实{2}为 {3}，当前草稿为 {4}；可点击体检自动同步或人工核对。",
                        option.Name,
                        option.Id,
                        definition.WeaponPowerName,
                        option.Power,
                        weaponPower));
            }
            if (definition.Id == R3CharacterId.Rance &&
                (weaponId == 7 || weaponId == 8))
            {
                warning = AppendWarning(
                    warning,
                    "该武器位于后期装备范围，可能影响剧情分支。");
            }
            return warning;
        }

        private static string BuildWeaponSpCostWarning(
            R3CharacterDef definition,
            int weaponId,
            int spCost,
            R3EquipmentOption option)
        {
            string warning = String.Empty;
            if (weaponId != 0 && option == null)
            {
                warning = AppendWarning(
                    warning,
                    "武器编号未识别，必要气力没有联动依据；按草稿值保存。");
            }
            else if (option != null && !option.HasSpCost)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "武器“{0}”没有已确认的必要气力联动规则；将按草稿值 {1} 保存，请人工确认。",
                        option.Name,
                        spCost));
            }
            else if (option != null && spCost != option.SpCost)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "武器“{0}”（编号 {1}）的已核实必要气力为 {2}，当前草稿为 {3}；可点击体检自动同步或人工核对。",
                        option.Name,
                        option.Id,
                        option.SpCost,
                        spCost));
            }
            if (definition.Id == R3CharacterId.Rance &&
                (weaponId == 7 || weaponId == 8))
            {
                warning = AppendWarning(
                    warning,
                    "该武器位于后期装备范围，可能影响剧情分支。");
            }
            return warning;
        }

        private static string BuildArmorSelectionWarning(
            R3CharacterDef definition,
            int armorId,
            R3EquipmentOption option)
        {
            string warning = String.Empty;
            if (armorId != 0 && option == null)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "未识别防具编号 {0}；脚本未核实该防具，按草稿值原样保存。",
                        armorId));
            }
            if (definition.Id == R3CharacterId.Rance && armorId == 6)
            {
                warning = AppendWarning(
                    warning,
                    "该防具位于后期装备范围，可能影响剧情分支。");
            }
            return warning;
        }

        private static string BuildArmorDefenseWarning(
            R3CharacterDef definition,
            int armorId,
            int armorDefense,
            R3EquipmentOption option)
        {
            string warning = String.Empty;
            if (armorId != 0 && option == null)
            {
                warning = AppendWarning(
                    warning,
                    "防具编号未识别，没有已核实的防御力联动规则；按草稿值原样保存。");
            }
            else if (option != null && armorDefense != option.Power)
            {
                warning = AppendWarning(
                    warning,
                    String.Format(
                        "防具“{0}”（编号 {1}）的已核实防御力为 {2}，当前草稿为 {3}；可点击体检自动同步或人工核对。",
                        option.Name,
                        option.Id,
                        option.Power,
                        armorDefense));
            }
            if (definition.Id == R3CharacterId.Rance && armorId == 6)
            {
                warning = AppendWarning(
                    warning,
                    "该防具位于后期装备范围，可能影响剧情分支。");
            }
            return warning;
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
