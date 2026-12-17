using System;
using System.Diagnostics;
using System.IO;

namespace R3Trainer.Core
{
    public static class ProcessGuard
    {
        public const string GameProcessName = "RANCE3";

        public static bool IsGameRunning()
        {
            return IsProcessRunning(GameProcessName);
        }

        public static bool IsProcessRunning(string processName)
        {
            if (String.IsNullOrWhiteSpace(processName))
                return false;

            Process[] processes = null;
            try
            {
                processes = Process.GetProcessesByName(processName);
                return processes.Length > 0;
            }
            catch
            {
                return true;
            }
            finally
            {
                if (processes != null)
                {
                    for (int index = 0; index < processes.Length; index++)
                        processes[index].Dispose();
                }
            }
        }

        public static void ThrowIfGameRunning()
        {
            if (IsGameRunning())
                throw new IOException("检测到 RANCE3 正在运行。请先关闭游戏，再保存或恢复存档。");
        }
    }
}

