using System;
using System.Collections.Generic;

namespace R3Trainer.Rance3
{
    public sealed class R3ItemDef
    {
        public int Index { get; private set; }
        public int VariableIndex { get; private set; }
        public string Name { get; private set; }
        public string EffectNote { get; private set; }
        public bool IsBooleanFlag { get; private set; }
        public bool SupportsBulkQuantity { get; private set; }
        public int ShopThreshold { get; private set; }

        public string VariableLabel
        {
            get { return "VAR" + VariableIndex.ToString(); }
        }

        internal R3ItemDef(
            int index,
            int variableIndex,
            string name,
            string effectNote,
            bool isBooleanFlag,
            bool supportsBulkQuantity,
            int shopThreshold)
        {
            Index = index;
            VariableIndex = variableIndex;
            Name = name;
            EffectNote = effectNote;
            IsBooleanFlag = isBooleanFlag;
            SupportsBulkQuantity = supportsBulkQuantity;
            ShopThreshold = shopThreshold;
        }
    }

    public static class R3ItemCatalog
    {
        public const int HealingHerbVariable = 190;
        public const int HealingHerbIndex = 0;

        private static readonly R3ItemDef[] items =
        {
            new R3ItemDef(
                0, 190, "世色癌",
                "体力回复 10；商店在数量 >30 时停止出售。",
                false, true, 30),
            new R3ItemDef(
                1, 261, "世色癌２",
                "体力回复 30；商店在数量 >30 时停止出售。",
                false, true, 30),
            new R3ItemDef(
                2, 262, "世色癌３",
                "体力回复 100；MZ1F 商店在数量 >10 时停止出售。",
                false, true, 10),
            new R3ItemDef(
                3, 192, "龙角惨",
                "气力完全回复；商店在数量 >30 时停止出售。",
                false, true, 30),
            new R3ItemDef(
                4, 191, "元气药剂",
                "体力完全回复；初始持有 1 个。",
                false, true, 0),
            new R3ItemDef(
                5, 263, "超钢铁饮料",
                "原版仅 1 表示持有（使用后回复 500 并置 0）；其他原始值保持原样。",
                true, false, 0),
            new R3ItemDef(
                6, 217, "回归木",
                "脱离迷宫；商店在数量 >10 时停止出售。",
                false, false, 10),
            new R3ItemDef(
                7, 382, "Ｖ３爆弹",
                "战斗用道具；商店在数量 >10 时停止出售。",
                false, true, 10),
            new R3ItemDef(
                8, 383, "Ｖ５爆弹",
                "战斗用道具；商店在数量 >10 时停止出售。",
                false, true, 10),
            new R3ItemDef(
                9, 385, "女孩咒缚",
                "战斗用道具；商店在数量 >10 时停止出售。",
                false, true, 10),
            new R3ItemDef(
                10, 257, "经验药水",
                "游戏内使用后指定角色经验 +500；本修改器只改数量。",
                false, false, 0),
            new R3ItemDef(
                11, 258, "等级露水",
                "游戏内使用后指定角色等级 +1，走独立机制，不等同于成长助手。",
                false, false, 0)
        };

        public static IList<R3ItemDef> Items
        {
            get { return Array.AsReadOnly(items); }
        }

        public static R3ItemDef FindByVariable(int variableIndex)
        {
            for (int index = 0; index < items.Length; index++)
            {
                if (items[index].VariableIndex == variableIndex)
                    return items[index];
            }
            return null;
        }
    }
}
