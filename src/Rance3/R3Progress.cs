using System;
using R3Trainer.Core;

namespace R3Trainer.Rance3
{
    public sealed class R3ProgressInfo
    {
        public int StageValue { get; private set; }
        public string StageLabel { get; private set; }
        public int MapValue { get; private set; }
        public int ScenePage { get; private set; }
        public int SceneIndex { get; private set; }

        internal R3ProgressInfo(
            int stageValue,
            string stageLabel,
            int mapValue,
            int scenePage,
            int sceneIndex)
        {
            StageValue = stageValue;
            StageLabel = stageLabel;
            MapValue = mapValue;
            ScenePage = scenePage;
            SceneIndex = sceneIndex;
        }
    }

    public static class R3Progress
    {
        public const int StageVariable = 210;
        public const int MapVariable = 194;

        public static R3ProgressInfo Read(SaveContainer save)
        {
            if (save == null)
                throw new ArgumentNullException("save");

            int stageValue = ReadOptional(save, StageVariable);
            return new R3ProgressInfo(
                stageValue,
                DescribeStage(stageValue),
                ReadOptional(save, MapVariable),
                save.ScenePage,
                save.SceneIndex);
        }

        public static string DescribeStage(int value)
        {
            if (value < 0)
                return "存档中不存在 VAR210";
            if (value >= 1 && value <= 4)
                return "阶段 " + value.ToString() + "（脚本门控值 1–4）";
            return "未确认值 " + value.ToString() + "（只读）";
        }

        private static int ReadOptional(SaveContainer save, int variableIndex)
        {
            SavePageInfo page;
            if (!save.TryGetPage(0, out page) ||
                variableIndex < 0 ||
                variableIndex >= page.ValueCount)
            {
                return -1;
            }
            return save.GetValue(0, variableIndex);
        }
    }
}
