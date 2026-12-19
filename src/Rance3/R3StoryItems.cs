using System;
using System.Collections.Generic;

namespace R3Trainer.Rance3
{
    public sealed class R3StoryOption
    {
        public int Value { get; private set; }
        public string Label { get; private set; }

        internal R3StoryOption(int value, string label)
        {
            Value = value;
            Label = label;
        }

        public override string ToString()
        {
            return Value.ToString() + " " + Label;
        }
    }

    public sealed class R3StoryFieldDef
    {
        public int Index { get; private set; }
        public int VariableIndex { get; private set; }
        public string Name { get; private set; }
        public string ScopeDetail { get; private set; }
        public string Explanation { get; private set; }
        public bool IsRisky { get; private set; }
        public IList<R3StoryOption> Options { get; private set; }

        public string VariableLabel
        {
            get { return "VAR" + VariableIndex.ToString(); }
        }

        internal R3StoryFieldDef(
            int index,
            int variableIndex,
            string name,
            string scopeDetail,
            string explanation,
            bool isRisky,
            R3StoryOption[] options)
        {
            Index = index;
            VariableIndex = variableIndex;
            Name = name;
            ScopeDetail = scopeDetail;
            Explanation = explanation;
            IsRisky = isRisky;
            Options = Array.AsReadOnly(options);
        }

        public bool HasOption(int value)
        {
            return FindOption(value) != null;
        }

        public R3StoryOption FindOption(int value)
        {
            for (int index = 0; index < Options.Count; index++)
            {
                if (Options[index].Value == value)
                    return Options[index];
            }
            return null;
        }
    }

    public static class R3StoryItemCatalog
    {
        private static readonly R3StoryOption[] BinaryOwned =
        {
            new R3StoryOption(0, "未持有"),
            new R3StoryOption(1, "已持有")
        };

        private static readonly R3StoryOption[] MirrorOptions =
        {
            new R3StoryOption(0, "未收集"),
            new R3StoryOption(1, "已收集 1/4"),
            new R3StoryOption(2, "已收集 2/4"),
            new R3StoryOption(3, "已收集 3/4"),
            new R3StoryOption(4, "已集齐 4/4")
        };

        private static readonly R3StoryFieldDef[] fields =
        {
            new R3StoryFieldDef(
                0, 265, "莉娅宝物钥匙",
                "MZ6F / 莉娅秘密房间",
                "宝箱写入 1；MZ6F 检查为 1 才能打开秘密房间。原版不会消耗。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                1, 266, "镜之碎片１",
                "VAR278=3 宝箱组",
                "每次开启对应宝箱递增 1，正常范围 0–4；集齐后营地显示完整镜面。直接设为 4 可能跳过逐片展示。",
                true,
                MirrorOptions),
            new R3StoryFieldDef(
                2, 267, "镜之碎片２",
                "VAR278=4 宝箱组",
                "每次开启对应宝箱递增 1，正常范围 0–4；集齐后营地显示完整镜面。直接设为 4 可能跳过逐片展示。",
                true,
                MirrorOptions),
            new R3StoryFieldDef(
                3, 446, "粉红之匙",
                "拉基尔（MZﾗｼﾞﾙ）",
                "从拉基尔女仆处获得并写入 1；用于打开当地门锁，不消耗。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                4, 449, "钟乳洞之键",
                "钟乳洞（MZｼｮｳﾆ）",
                "宝箱写入 1；用于打开钟乳洞门锁。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                5, 478, "地下牢钥匙",
                "利萨斯城地下牢（MZﾛｳ）",
                "宝箱写入 1；用于进入地下牢牢房。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                6, 509, "信徒ＣＡＲＤ",
                "哈尼瓦教神殿（MZﾊﾆﾜ）/ 道具店对话",
                "神殿宝箱写入 1；可通过神殿门禁并向道具店表明信徒身份，不消耗。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                7, 444, "蛋",
                "恶魔洞窟（MZｱｸﾏ2 → MZｱｸﾏ）",
                "在恶魔洞窟2获得写入 1；交给猫球后写回 0 并解除永久梯子。写回 1 可能重复交换事件。",
                true,
                BinaryOwned),
            new R3StoryFieldDef(
                8, 259, "便携式ＭＶＲ",
                "MZ1F 商店 / 地下牢 / MVR.ADV",
                "0 未持有，1 已持有；营地使用时会临时写 2，MVR 脚本随后写回 1。非标准临时状态保持原值。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                9, 216, "泉之女神的精华",
                "道具店活动 / 哈尼瓦教神殿 / 媞提湖",
                "0 未持有，1 已持有；在媞提湖使用后写回 0。",
                false,
                BinaryOwned),
            new R3StoryFieldDef(
                10, 254, "幸运戒指",
                "通关后开发者房间赠礼（ALICE.ADV）",
                "持有后 FIGT1 在战斗结算时把经验与金钱乘 10；关闭可恢复原倍率。",
                true,
                BinaryOwned),
            new R3StoryFieldDef(
                11, 204, "恶魔凭证",
                "剧情入口 / FIGT1 战斗",
                "持有后战斗自动召唤菲莉斯；未开启 VAR545 时退出战斗可能重置迷宫，影响任务推进。",
                true,
                BinaryOwned)
        };

        public static IList<R3StoryFieldDef> Fields
        {
            get { return Array.AsReadOnly(fields); }
        }

        public static R3StoryFieldDef FindByVariable(int variableIndex)
        {
            for (int index = 0; index < fields.Length; index++)
            {
                if (fields[index].VariableIndex == variableIndex)
                    return fields[index];
            }
            return null;
        }
    }
}
