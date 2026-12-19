using System;
using System.IO;
using System.Security.Cryptography;
using R3Trainer.Rance3;

namespace R3Trainer.Core
{
    public sealed class SaveWriteResult
    {
        public string BackupPath { get; private set; }
        public string PreRestoreBackupPath { get; private set; }

        internal SaveWriteResult(string backupPath, string preRestoreBackupPath)
        {
            BackupPath = backupPath;
            PreRestoreBackupPath = preRestoreBackupPath;
        }
    }

    public static class SaveWriter
    {
        public static void ValidateBackupFile(string currentPath)
        {
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定当前存档路径。", "currentPath");

            string backupPath = Path.GetFullPath(currentPath) + ".bak";
            if (!File.Exists(backupPath))
                throw new FileNotFoundException("当前存档没有 .bak 备份。", backupPath);
            ValidateBytes(File.ReadAllBytes(backupPath), ".bak 备份");
        }

        public static SaveWriteResult Write(
            SaveContainer proposed,
            string currentPath,
            byte[] expectedOriginalBytes)
        {
            if (proposed == null)
                throw new ArgumentNullException("proposed");
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定当前存档路径。", "currentPath");
            if (expectedOriginalBytes == null)
                throw new ArgumentNullException("expectedOriginalBytes");

            ProcessGuard.ThrowIfGameRunning();

            string fullPath = Path.GetFullPath(currentPath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("当前存档不存在。", fullPath);

            byte[] currentBytes = File.ReadAllBytes(fullPath);
            if (!BytesEqual(currentBytes, expectedOriginalBytes))
                throw new IOException("存档在加载后已被其他程序修改。请重新加载后再操作。");

            byte[] candidateBytes = proposed.ToArray();
            ValidateBytes(candidateBytes, "候选存档");

            string tempPath = fullPath + ".tmp";
            string backupPath = fullPath + ".bak";
            bool replaced = false;
            try
            {
                WriteAndFlush(tempPath, candidateBytes);
                if (!BytesEqual(File.ReadAllBytes(tempPath), candidateBytes))
                    throw new IOException("临时文件写入后校验不一致。");
                ValidateBytes(File.ReadAllBytes(tempPath), "临时存档");

                if (!BytesEqual(File.ReadAllBytes(fullPath), expectedOriginalBytes))
                    throw new IOException("存档在写盘前再次发生变化。请重新加载后再操作。");

                File.Copy(fullPath, backupPath, true);
                byte[] backupBytes = File.ReadAllBytes(backupPath);
                if (!BytesEqual(backupBytes, expectedOriginalBytes))
                    throw new IOException("自动备份与已加载的原存档不一致。");
                ValidateBytes(backupBytes, "自动备份");

                if (!BytesEqual(File.ReadAllBytes(fullPath), expectedOriginalBytes))
                    throw new IOException("存档在备份完成后发生变化。请重新加载后再操作。");

                File.Replace(tempPath, fullPath, null);
                replaced = true;

                byte[] writtenBytes = File.ReadAllBytes(fullPath);
                if (!BytesEqual(writtenBytes, candidateBytes))
                    throw new IOException("替换后的存档与候选字节不一致。");
                ValidateBytes(writtenBytes, "写入后的存档");
                return new SaveWriteResult(backupPath, null);
            }
            catch (PlatformNotSupportedException ex)
            {
                throw new IOException("当前文件系统不支持安全原子替换，存档未改动。", ex);
            }
            catch
            {
                if (replaced)
                    TryRestoreAfterFailedVerification(fullPath, backupPath, expectedOriginalBytes);
                throw;
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        public static SaveWriteResult RestoreBackup(
            string currentPath,
            byte[] expectedCurrentBytes)
        {
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定当前存档路径。", "currentPath");

            ProcessGuard.ThrowIfGameRunning();

            string fullPath = Path.GetFullPath(currentPath);
            string backupPath = fullPath + ".bak";
            string preRestorePath = fullPath + ".before-restore.bak";
            string tempPath = fullPath + ".restore.tmp";

            if (!File.Exists(backupPath))
                throw new FileNotFoundException("当前存档没有 .bak 备份。", backupPath);

            byte[] backupBytes = File.ReadAllBytes(backupPath);
            ValidateBytes(backupBytes, ".bak 备份");

            if (expectedCurrentBytes != null && File.Exists(fullPath))
            {
                if (!BytesEqual(File.ReadAllBytes(fullPath), expectedCurrentBytes))
                    throw new IOException("存档在加载后已被其他程序修改。请重新加载后再恢复。");
            }

            if (File.Exists(fullPath))
            {
                byte[] currentBytes = File.ReadAllBytes(fullPath);
                File.Copy(fullPath, preRestorePath, true);
                if (!BytesEqual(File.ReadAllBytes(preRestorePath), currentBytes))
                    throw new IOException("恢复前备份没有完整保存当前存档。");
                ValidateBytes(File.ReadAllBytes(preRestorePath), "恢复前备份");
            }

            bool replaced = false;
            try
            {
                WriteAndFlush(tempPath, backupBytes);
                if (!BytesEqual(File.ReadAllBytes(tempPath), backupBytes))
                    throw new IOException("恢复临时文件校验失败。");
                ValidateBytes(File.ReadAllBytes(tempPath), "恢复临时文件");

                ReplaceForRestore(tempPath, fullPath, preRestorePath);
                replaced = true;

                byte[] restoredBytes = File.ReadAllBytes(fullPath);
                if (!BytesEqual(restoredBytes, backupBytes))
                    throw new IOException("恢复后的存档与 .bak 不一致。");
                ValidateBytes(restoredBytes, "恢复后的存档");
                return new SaveWriteResult(backupPath, preRestorePath);
            }
            catch (PlatformNotSupportedException ex)
            {
                throw new IOException("当前文件系统不支持安全原子替换，存档未恢复。", ex);
            }
            catch
            {
                if (replaced && File.Exists(preRestorePath))
                    TryRestoreAfterFailedVerification(fullPath, preRestorePath, expectedCurrentBytes);
                throw;
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        private static void ReplaceForRestore(string tempPath, string fullPath, string currentBackup)
        {
            if (File.Exists(fullPath))
            {
                File.Replace(tempPath, fullPath, null);
                return;
            }

            File.Move(tempPath, fullPath);
        }

        private static void TryRestoreAfterFailedVerification(
            string fullPath,
            string sourceBackupPath,
            byte[] desiredBytes)
        {
            string rollbackTemp = fullPath + ".rollback.tmp";
            try
            {
                if (desiredBytes == null || !File.Exists(sourceBackupPath))
                    return;
                byte[] rollbackBytes = BytesEqual(
                    File.ReadAllBytes(sourceBackupPath),
                    desiredBytes)
                    ? File.ReadAllBytes(sourceBackupPath)
                    : desiredBytes;
                WriteAndFlush(rollbackTemp, rollbackBytes);
                ValidateBytes(File.ReadAllBytes(rollbackTemp), "回滚存档");
                ReplaceForRestore(rollbackTemp, fullPath, null);
            }
            catch
            {
            }
            finally
            {
                TryDelete(rollbackTemp);
            }
        }

        private static void ValidateBytes(byte[] bytes, string description)
        {
            try
            {
                SaveContainer save = SaveContainer.FromBytes(bytes);
                R3Profile.ValidateRequiredFields(save);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(description + "不是受支持且完整的 R3 存档：" + ex.Message, ex);
            }
        }

        private static void WriteAndFlush(string path, byte[] bytes)
        {
            using (FileStream stream = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;

            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] leftHash = algorithm.ComputeHash(left);
                byte[] rightHash = algorithm.ComputeHash(right);
                if (leftHash.Length != rightHash.Length)
                    return false;
                for (int index = 0; index < leftHash.Length; index++)
                {
                    if (leftHash[index] != rightHash[index])
                        return false;
                }
                return true;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
            }
        }
    }
}

