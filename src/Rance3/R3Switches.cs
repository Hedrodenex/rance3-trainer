using System;
using System.Collections.Generic;

namespace R3Trainer.Rance3
{
    public enum R3SettingKind
    {
        OriginalCampSetting,
        TargetBuildCheatMenu
    }

    public sealed class R3SettingOption
    {
        public int Value { get; private set; }
        public string Label { get; private set; }

        internal R3SettingOption(int value, string label)
        {
            Value = value;
            Label = label;
        }
    }

    public sealed class R3SettingDef
    {
        public int Index { get; private set; }
        public int VariableIndex { get; private set; }
        public string Name { get; private set; }
        public R3SettingKind Kind { get; private set; }
        public IList<R3SettingOption> Options { get; private set; }
        public string Note { get; private set; }

        public bool IsOriginal
        {
            get { return Kind == R3SettingKind.OriginalCampSetting; }
        }

        public string KindLabel
        {
            get
            {
                return IsOriginal
                    ? "原版营地设置"
                    : "目标汉化版内置菜单";
            }
        }

        internal R3SettingDef(
            int index,
            int variableIndex,
            string name,
            R3SettingKind kind,
            R3SettingOption[] options,
            string note)
        {
            Index = index;
            VariableIndex = variableIndex;
            Name = name;
            Kind = kind;
            Options = Array.AsReadOnly(options);
            Note = note;
        }

        public bool HasOption(int value)
        {
            return FindOption(value) != null;
        }

        public R3SettingOption FindOption(int value)
        {
            for (int index = 0; index < Options.Count; index++)
            {
                if (Options[index].Value == value)
                    return Options[index];
            }
            return null;
        }
    }

    public static class R3SettingCatalog
    {
        public const int MoveSpeedVariable = 31;
        public const int BattleWaitVariable = 202;
        public const int BattleMoveSkillVariable = 543;
        public const int NoEncountersVariable = 544;
        public const int DemonCertificateSafeVariable = 545;

        private static readonly R3SettingDef[] settings =
        {
            new R3SettingDef(
                0, MoveSpeedVariable, "移动速度",
                R3SettingKind.OriginalCampSetting,
                new R3SettingOption[]
                {
                    new R3SettingOption(8, "普通"),
                    new R3SettingOption(4, "高速"),
                    new R3SettingOption(12, "低速")
                },
                "原版营地“移动速度”；SUBCALL.ADV 的 SUBCALL_1a92 与 キャンプ1.ADV 均确认 8/4/12。"),
            new R3SettingDef(
                1, BattleWaitVariable, "战斗等待",
                R3SettingKind.OriginalCampSetting,
                new R3SettingOption[]
                {
                    new R3SettingOption(30, "普通"),
                    new R3SettingOption(1, "高速"),
                    new R3SettingOption(100, "低速")
                },
                "原版营地“战斗等待”；キャンプ1.ADV 直接写入 30/1/100。"),
            new R3SettingDef(
                2, BattleMoveSkillVariable, "移动后可选技能",
                R3SettingKind.TargetBuildCheatMenu,
                new R3SettingOption[]
                {
                    new R3SettingOption(0, "关闭"),
                    new R3SettingOption(1, "开启")
                },
                "目标汉化版“作弊菜单”新增，不是原版日文功能；FIGT1.ADV 手动战斗分支读取 0/1，可在营地改回。"),
            new R3SettingDef(
                3, NoEncountersVariable, "不会遭遇敌人",
                R3SettingKind.TargetBuildCheatMenu,
                new R3SettingOption[]
                {
                    new R3SettingOption(0, "关闭"),
                    new R3SettingOption(1, "开启")
                },
                "目标汉化版“作弊菜单”新增，不是原版日文功能；MAPA/B/C 与迷宫脚本的随机遭遇检查读取 0/1，固定战斗仍会发生。"),
            new R3SettingDef(
                4, DemonCertificateSafeVariable, "恶魔凭证无副作用",
                R3SettingKind.TargetBuildCheatMenu,
                new R3SettingOption[]
                {
                    new R3SettingOption(0, "关闭"),
                    new R3SettingOption(1, "开启")
                },
                "目标汉化版“作弊菜单”新增，不是原版日文功能；FIGT1.ADV 持有恶魔凭证时跳过战后迷宫重置，可在营地改回。")
        };

        public static IList<R3SettingDef> Settings
        {
            get { return Array.AsReadOnly(settings); }
        }

        public static R3SettingDef FindByVariable(int variableIndex)
        {
            for (int index = 0; index < settings.Length; index++)
            {
                if (settings[index].VariableIndex == variableIndex)
                    return settings[index];
            }
            return null;
        }

        public static int GetOptionValue(int variableIndex, string label)
        {
            R3SettingDef definition = FindByVariable(variableIndex);
            if (definition == null)
                throw new ArgumentOutOfRangeException("variableIndex");
            for (int index = 0; index < definition.Options.Count; index++)
            {
                if (String.Equals(
                    definition.Options[index].Label,
                    label,
                    StringComparison.Ordinal))
                {
                    return definition.Options[index].Value;
                }
            }
            throw new ArgumentException("设置选项不存在：" + label, "label");
        }
    }
}
