using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using R3Trainer.Rance3;

namespace R3Trainer.Core
{
    public enum SnapshotKind
    {
        Original,
        Auto,
        Manual
    }

    public sealed class BackupEntry
    {
        public string FilePath { get; private set; }
        public string FileName { get; private set; }
        public DateTime Timestamp { get; private set; }
        public SnapshotKind Kind { get; private set; }
        public string Note { get; private set; }
        public long Size { get; private set; }
        public bool IsValid { get; private set; }
        public string ValidationError { get; private set; }

        public string KindLabel
        {
            get
            {
                if (Kind == SnapshotKind.Original)
                    return "原始";
                if (Kind == SnapshotKind.Manual)
                    return "手动";
                return "自动";
            }
        }

        internal BackupEntry(
            string filePath,
            string fileName,
            DateTime timestamp,
            SnapshotKind kind,
            string note,
            long size,
            bool isValid,
            string validationError)
        {
            FilePath = filePath;
            FileName = fileName;
            Timestamp = timestamp;
            Kind = kind;
            Note = note;
            Size = size;
            IsValid = isValid;
            ValidationError = validationError;
        }
    }

    public sealed class RestoreSnapshotResult
    {
        public bool Changed { get; private set; }
        public BackupEntry BeforeRestoreSnapshot { get; private set; }
        public string BackupPath { get; private set; }

        internal RestoreSnapshotResult(
            bool changed,
            BackupEntry beforeRestoreSnapshot,
            string backupPath)
        {
            Changed = changed;
            BeforeRestoreSnapshot = beforeRestoreSnapshot;
            BackupPath = backupPath;
        }
    }

    public static class BackupHistory
    {
        public const int MaxAutoSnapshots = 20;
        public const int MaxManualSnapshots = 20;
        public const int MaxNoteLength = 120;

        private const string TimestampFormat = "yyyyMMdd-HHmmss-fff";

        public static string GetBackupDirectory(string savePath)
        {
            if (String.IsNullOrWhiteSpace(savePath))
                throw new ArgumentException("没有指定存档路径。", "savePath");

            string fullPath = Path.GetFullPath(savePath);
            string directory = Path.GetDirectoryName(fullPath);
            string baseName = Path.GetFileNameWithoutExtension(fullPath);
            if (String.IsNullOrEmpty(directory) || String.IsNullOrEmpty(baseName))
                throw new ArgumentException("存档路径无效。", "savePath");
            return Path.Combine(Path.Combine(directory, "backups"), baseName);
        }

        public static BackupEntry CreateSnapshot(
            string savePath,
            SnapshotKind requestedKind,
            string note)
        {
            return CreateSnapshot(savePath, requestedKind, note, null);
        }

        public static BackupEntry CreateSnapshot(
            string savePath,
            SnapshotKind requestedKind,
            string note,
            byte[] expectedSourceBytes)
        {
            if (String.IsNullOrWhiteSpace(savePath))
                throw new ArgumentException("没有指定存档路径。", "savePath");

            SaveContainer save = SaveContainer.Load(savePath);
            byte[] bytes = save.ToArray();
            if (expectedSourceBytes != null && !BytesEqual(bytes, expectedSourceBytes))
            {
                throw new IOException(
                    "存档在加载后已被其他程序修改，未创建快照。请重新读取后再操作。");
            }
            return CreateSnapshotCore(savePath, bytes, requestedKind, note);
        }

        public static List<BackupEntry> List(string savePath)
        {
            List<BackupEntry> entries = new List<BackupEntry>();
            if (String.IsNullOrWhiteSpace(savePath))
                return entries;

            string backupDirectory = GetBackupDirectory(savePath);
            if (!Directory.Exists(backupDirectory))
                return entries;

            string[] patterns = { "original-*.asd", "auto-*.asd", "manual-*.asd" };
            for (int patternIndex = 0; patternIndex < patterns.Length; patternIndex++)
            {
                string[] files = Directory.GetFiles(backupDirectory, patterns[patternIndex]);
                for (int fileIndex = 0; fileIndex < files.Length; fileIndex++)
                {
                    if (IsSnapshotFile(files[fileIndex]))
                        entries.Add(ReadEntry(files[fileIndex]));
                }
            }

            entries.Sort(delegate(BackupEntry left, BackupEntry right)
            {
                int result = right.Timestamp.CompareTo(left.Timestamp);
                if (result != 0)
                    return result;
                return String.CompareOrdinal(right.FileName, left.FileName);
            });
            return entries;
        }

        public static bool IsCurrentSaveEqualToSnapshot(
            string currentPath,
            string snapshotPath)
        {
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定当前存档路径。", "currentPath");
            if (String.IsNullOrWhiteSpace(snapshotPath))
                throw new ArgumentException("没有指定快照路径。", "snapshotPath");

            string fullCurrentPath = Path.GetFullPath(currentPath);
            string fullSnapshotPath = Path.GetFullPath(snapshotPath);
            if (!File.Exists(fullCurrentPath))
                throw new FileNotFoundException("找不到当前存档。", fullCurrentPath);
            if (!File.Exists(fullSnapshotPath))
                throw new FileNotFoundException("找不到快照文件。", fullSnapshotPath);

            return BytesEqual(
                File.ReadAllBytes(fullCurrentPath),
                File.ReadAllBytes(fullSnapshotPath));
        }

        public static void SaveNote(string snapshotPath, string note)
        {
            if (String.IsNullOrWhiteSpace(snapshotPath))
                throw new ArgumentException("没有指定快照路径。", "snapshotPath");

            string fullPath = Path.GetFullPath(snapshotPath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("找不到快照文件。", fullPath);
            if (!IsSnapshotFile(fullPath))
                throw new InvalidOperationException("只能修改历史快照的备注。");
            string validationError;
            if (!TryValidateSnapshot(fullPath, out validationError))
            {
                throw new InvalidDataException(
                    "该快照已损坏，不能修改备注：" + validationError);
            }

            string cleanNote = CleanNote(note);
            string notePath = NotePathFor(fullPath);
            if (cleanNote.Length == 0)
            {
                if (File.Exists(notePath))
                    File.Delete(notePath);
                return;
            }
            WriteNoteFile(fullPath, cleanNote);
        }

        public static RestoreSnapshotResult RestoreSnapshot(
            string currentPath,
            string snapshotPath,
            byte[] expectedCurrentBytes)
        {
            if (String.IsNullOrWhiteSpace(currentPath))
                throw new ArgumentException("没有指定当前存档路径。", "currentPath");
            if (String.IsNullOrWhiteSpace(snapshotPath))
                throw new ArgumentException("没有指定快照路径。", "snapshotPath");

            ProcessGuard.ThrowIfGameRunning();

            string fullCurrentPath = Path.GetFullPath(currentPath);
            string fullSnapshotPath = Path.GetFullPath(snapshotPath);
            string backupDirectory = GetBackupDirectory(fullCurrentPath);
            string snapshotDirectory = Path.GetDirectoryName(fullSnapshotPath);
            if (!String.Equals(
                backupDirectory,
                snapshotDirectory,
                StringComparison.OrdinalIgnoreCase) ||
                !IsSnapshotFile(fullSnapshotPath))
            {
                throw new InvalidOperationException("只能从当前存档的历史目录恢复快照。");
            }
            if (!File.Exists(fullSnapshotPath))
                throw new FileNotFoundException("找不到快照文件。", fullSnapshotPath);
            if (!File.Exists(fullCurrentPath))
                throw new FileNotFoundException("找不到当前存档。", fullCurrentPath);

            byte[] snapshotBytes = File.ReadAllBytes(fullSnapshotPath);
            SaveContainer snapshot = ValidateSnapshotBytes(snapshotBytes);
            byte[] currentBytes = File.ReadAllBytes(fullCurrentPath);
            if (expectedCurrentBytes != null && !BytesEqual(currentBytes, expectedCurrentBytes))
            {
                throw new IOException(
                    "存档在加载后已被其他程序修改。请重新读取后再恢复。");
            }
            if (BytesEqual(currentBytes, snapshotBytes))
            {
                return new RestoreSnapshotResult(false, null, null);
            }

            BackupEntry beforeRestore = CreateSnapshotCore(
                fullCurrentPath,
                currentBytes,
                SnapshotKind.Auto,
                "恢复前自动备份");
            SaveWriteResult writeResult = SaveWriter.Write(
                snapshot,
                fullCurrentPath,
                expectedCurrentBytes ?? currentBytes);
            if (!BytesEqual(File.ReadAllBytes(fullCurrentPath), snapshotBytes))
                throw new IOException("恢复后的存档与所选快照不一致。");

            return new RestoreSnapshotResult(
                true,
                beforeRestore,
                writeResult.BackupPath);
        }

        private static BackupEntry CreateSnapshotCore(
            string savePath,
            byte[] bytes,
            SnapshotKind requestedKind,
            string note)
        {
            ValidateSnapshotBytes(bytes);
            string backupDirectory = GetBackupDirectory(savePath);
            Directory.CreateDirectory(backupDirectory);

            SnapshotKind kind = requestedKind;
            if (!HasOriginal(backupDirectory))
                kind = SnapshotKind.Original;
            else if (kind == SnapshotKind.Original)
                kind = SnapshotKind.Auto;

            string prefix = PrefixFor(kind);
            string targetPath = null;
            DateTime timestamp = DateTime.Now;
            for (int attempt = 0; attempt < 5000; attempt++)
            {
                string fileName = prefix + "-"
                    + timestamp.ToString(TimestampFormat, CultureInfo.InvariantCulture)
                    + ".asd";
                timestamp = timestamp.AddMilliseconds(1);
                string candidate = Path.Combine(backupDirectory, fileName);
                if (File.Exists(candidate))
                    continue;

                string tempPath = Path.Combine(
                    backupDirectory,
                    "." + fileName + "." + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    WriteAndFlush(tempPath, bytes);
                    ValidateSnapshotFile(tempPath);
                    try
                    {
                        File.Move(tempPath, candidate);
                        targetPath = candidate;
                        break;
                    }
                    catch (IOException)
                    {
                        if (!File.Exists(candidate))
                            throw;
                    }
                }
                finally
                {
                    TryDelete(tempPath);
                }
            }
            if (targetPath == null)
                throw new IOException("无法生成唯一的快照文件名。");

            string cleanNote = CleanNote(note);
            if (cleanNote.Length > 0)
                WriteNoteFile(targetPath, cleanNote);
            Prune(backupDirectory);
            return ReadEntry(targetPath);
        }

        private static bool HasOriginal(string backupDirectory)
        {
            string[] files = Directory.GetFiles(backupDirectory, "original-*.asd");
            for (int index = 0; index < files.Length; index++)
            {
                string error;
                if (TryValidateSnapshot(files[index], out error))
                    return true;
            }
            return false;
        }

        private static void Prune(string backupDirectory)
        {
            PruneKind(backupDirectory, "auto-*.asd", MaxAutoSnapshots);
            PruneKind(backupDirectory, "manual-*.asd", MaxManualSnapshots);
        }

        private static void PruneKind(
            string backupDirectory,
            string pattern,
            int maximumCount)
        {
            string[] files = Directory.GetFiles(backupDirectory, pattern);
            List<BackupEntry> entries = new List<BackupEntry>();
            for (int index = 0; index < files.Length; index++)
            {
                if (IsSnapshotFile(files[index]))
                    entries.Add(ReadEntry(files[index]));
            }
            if (entries.Count <= maximumCount)
                return;

            entries.Sort(delegate(BackupEntry left, BackupEntry right)
            {
                int result = right.Timestamp.CompareTo(left.Timestamp);
                if (result != 0)
                    return result;
                return String.CompareOrdinal(right.FileName, left.FileName);
            });
            for (int index = maximumCount; index < entries.Count; index++)
            {
                try
                {
                    File.Delete(entries[index].FilePath);
                    string notePath = NotePathFor(entries[index].FilePath);
                    if (File.Exists(notePath))
                        File.Delete(notePath);
                }
                catch
                {
                }
            }
        }

        private static BackupEntry ReadEntry(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            int dash = fileName.IndexOf('-');
            string prefix = dash > 0 ? fileName.Substring(0, dash) : String.Empty;
            SnapshotKind kind = SnapshotKind.Auto;
            if (prefix == "original")
                kind = SnapshotKind.Original;
            else if (prefix == "manual")
                kind = SnapshotKind.Manual;

            DateTime timestamp;
            string timestampText = dash > 0 ? fileName.Substring(dash + 1) : fileName;
            if (timestampText.EndsWith(".asd", StringComparison.OrdinalIgnoreCase))
                timestampText = timestampText.Substring(0, timestampText.Length - 4);
            if (!DateTime.TryParseExact(
                timestampText,
                TimestampFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out timestamp))
            {
                timestamp = File.GetLastWriteTime(filePath);
            }

            string validationError;
            bool isValid = TryValidateSnapshot(filePath, out validationError);
            return new BackupEntry(
                filePath,
                fileName,
                timestamp,
                kind,
                ReadNote(filePath),
                ReadFileSize(filePath),
                isValid,
                validationError);
        }

        private static bool IsSnapshotFile(string filePath)
        {
            string fileName = Path.GetFileName(filePath);
            if (!fileName.EndsWith(".asd", StringComparison.OrdinalIgnoreCase))
                return false;
            return fileName.StartsWith("original-", StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith("auto-", StringComparison.OrdinalIgnoreCase)
                || fileName.StartsWith("manual-", StringComparison.OrdinalIgnoreCase);
        }

        private static string PrefixFor(SnapshotKind kind)
        {
            if (kind == SnapshotKind.Original)
                return "original";
            if (kind == SnapshotKind.Manual)
                return "manual";
            return "auto";
        }

        private static string ReadNote(string snapshotPath)
        {
            string notePath = NotePathFor(snapshotPath);
            if (!File.Exists(notePath))
                return String.Empty;
            try
            {
                return CleanNote(File.ReadAllText(notePath, Encoding.UTF8));
            }
            catch
            {
                return String.Empty;
            }
        }

        private static void WriteNoteFile(string snapshotPath, string cleanNote)
        {
            string notePath = NotePathFor(snapshotPath);
            string tempPath = notePath + ".tmp";
            try
            {
                File.WriteAllText(tempPath, cleanNote, new UTF8Encoding(false));
                if (File.Exists(notePath))
                    File.Replace(tempPath, notePath, null);
                else
                    File.Move(tempPath, notePath);
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        private static string NotePathFor(string snapshotPath)
        {
            return snapshotPath + ".note.txt";
        }

        private static string CleanNote(string note)
        {
            if (String.IsNullOrEmpty(note))
                return String.Empty;
            string clean = note
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Replace("\t", " ")
                .Trim();
            if (clean.Length > MaxNoteLength)
                clean = clean.Substring(0, MaxNoteLength);
            return clean;
        }

        private static long ReadFileSize(string filePath)
        {
            try
            {
                return new FileInfo(filePath).Length;
            }
            catch
            {
                return 0;
            }
        }

        private static SaveContainer ValidateSnapshotBytes(byte[] bytes)
        {
            SaveContainer save = SaveContainer.FromBytes(bytes);
            R3Profile.ValidateRequiredFields(save);
            return save;
        }

        private static void ValidateSnapshotFile(string filePath)
        {
            ValidateSnapshotBytes(File.ReadAllBytes(filePath));
        }

        private static bool TryValidateSnapshot(
            string filePath,
            out string error)
        {
            try
            {
                ValidateSnapshotFile(filePath);
                error = String.Empty;
                return true;
            }
            catch (Exception ex)
            {
                error = String.IsNullOrEmpty(ex.Message)
                    ? ex.GetType().Name
                    : ex.Message;
                return false;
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
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                    return false;
            }
            return true;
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
