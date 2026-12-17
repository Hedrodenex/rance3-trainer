using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace R3Trainer.Core
{
    public enum SaveFormat
    {
        XSystem35SavaData,
        System35SaveData,
        System38SaveData
    }

    public sealed class SavePageInfo
    {
        public int PageNumber { get; private set; }
        public int Offset { get; private set; }
        public int ValueOffset { get; private set; }
        public int ByteSize { get; private set; }
        public int ValueCount { get; private set; }

        internal SavePageInfo(int pageNumber, int offset, int byteSize)
        {
            PageNumber = pageNumber;
            Offset = offset;
            ValueOffset = offset + 16;
            ByteSize = byteSize;
            ValueCount = byteSize / 2;
        }
    }

    public sealed class SaveContainer
    {
        public const int HeaderSize = 0x1000;
        public const int VarSysOffset = 0x870;
        public const int VarSysCount = 256;
        public const int StackInfoOffset = 0x860;
        public const int StringVarsOffset = 0x864;
        public const int ScenePageOffset = 0x50;
        public const int SceneIndexOffset = 0x54;
        public const int SaveDataVersion = 0x350200;

        private const int RegionHeaderSize = 16;

        private readonly byte[] data;
        private readonly Dictionary<int, SavePageInfo> pages;

        public SaveFormat Format { get; private set; }
        public string Signature { get; private set; }
        public int Version { get; private set; }
        public string GameName { get; private set; }
        public int ScenePage { get; private set; }
        public int SceneIndex { get; private set; }
        public int StackOffset { get; private set; }
        public int StackByteSize { get; private set; }
        public int StringVarsOffsetValue { get; private set; }
        public int StringVarsByteSize { get; private set; }
        public int StringVarsCount { get; private set; }
        public int StringVarsMaxLength { get; private set; }
        public bool HasXs35Marker { get; private set; }
        public bool HasSystem38StackFooter { get; private set; }
        public int FooterStackByteSize { get; private set; }
        public int Length { get { return data.Length; } }

        public IEnumerable<SavePageInfo> Pages
        {
            get
            {
                List<SavePageInfo> result = new List<SavePageInfo>(pages.Values);
                result.Sort(delegate(SavePageInfo left, SavePageInfo right)
                {
                    return left.PageNumber.CompareTo(right.PageNumber);
                });
                return result;
            }
        }

        private SaveContainer(byte[] bytes)
        {
            data = bytes;
            pages = new Dictionary<int, SavePageInfo>();
        }

        public static SaveContainer Load(string path)
        {
            if (String.IsNullOrWhiteSpace(path))
                throw new InvalidDataException("没有指定存档文件。");
            if (!File.Exists(path))
                throw new FileNotFoundException("找不到存档文件。", path);
            return FromBytes(File.ReadAllBytes(path));
        }

        public static SaveContainer FromBytes(byte[] bytes)
        {
            if (bytes == null)
                throw new ArgumentNullException("bytes");

            SaveContainer save = new SaveContainer((byte[])bytes.Clone());
            save.Parse();
            return save;
        }

        public bool TryGetPage(int pageNumber, out SavePageInfo page)
        {
            return pages.TryGetValue(pageNumber, out page);
        }

        public ushort GetValue(int pageNumber, int index)
        {
            SavePageInfo page;
            if (!pages.TryGetValue(pageNumber, out page))
                throw new ArgumentOutOfRangeException("pageNumber", "存档中不存在该变量页。");
            if (index < 0 || index >= page.ValueCount)
                throw new ArgumentOutOfRangeException("index", "变量索引超出该页范围。");

            int offset = page.ValueOffset + index * 2;
            return (ushort)(data[offset] | (data[offset + 1] << 8));
        }

        public void SetValue(int pageNumber, int index, int value)
        {
            if (value < 0 || value > UInt16.MaxValue)
                throw new ArgumentOutOfRangeException("value", "变量值必须位于 0..65535。");

            SavePageInfo page;
            if (!pages.TryGetValue(pageNumber, out page))
                throw new ArgumentOutOfRangeException("pageNumber", "存档中不存在该变量页。");
            if (index < 0 || index >= page.ValueCount)
                throw new ArgumentOutOfRangeException("index", "变量索引超出该页范围。");

            int offset = page.ValueOffset + index * 2;
            data[offset] = (byte)(value & 0xff);
            data[offset + 1] = (byte)((value >> 8) & 0xff);
        }

        public List<KeyValuePair<int, ushort>> GetNonZeroValues(int pageNumber)
        {
            SavePageInfo page;
            if (!pages.TryGetValue(pageNumber, out page))
                return new List<KeyValuePair<int, ushort>>();

            List<KeyValuePair<int, ushort>> result = new List<KeyValuePair<int, ushort>>();
            for (int index = 0; index < page.ValueCount; index++)
            {
                ushort value = GetValue(pageNumber, index);
                if (value != 0)
                    result.Add(new KeyValuePair<int, ushort>(index, value));
            }
            return result;
        }

        public byte[] ToArray()
        {
            return (byte[])data.Clone();
        }

        private void Parse()
        {
            if (data.Length < HeaderSize + RegionHeaderSize)
                throw new InvalidDataException("存档文件太小，不是受支持的 System3 存档。");

            Signature = ReadFixedAscii(0, 32);
            Format = ParseFormat(Signature);

            Version = ReadInt32(0x20);
            if (Version != SaveDataVersion)
                throw new InvalidDataException(String.Format(
                    "存档版本不匹配：0x{0:X8}，预期 0x{1:X8}。", Version, SaveDataVersion));

            GameName = ReadFixedAscii(0x24, 28);
            ScenePage = ReadInt32(ScenePageOffset);
            SceneIndex = ReadInt32(SceneIndexOffset);
            StackOffset = ReadInt32(StackInfoOffset);
            StringVarsOffsetValue = ReadInt32(StringVarsOffset);

            List<DataRegion> regions = new List<DataRegion>();
            ParseStack(regions);
            ParseStringVars(regions);
            ParsePages(regions);
            ValidateRegions(regions);
            DetectFooter(regions);
        }

        private SaveFormat ParseFormat(string signature)
        {
            if (signature == "System3.5 SavaData(c)ALICE-SOFT")
                return SaveFormat.XSystem35SavaData;
            if (signature == "System3.5 SaveData(c)ALICE-SOFT")
                return SaveFormat.System35SaveData;
            if (signature == "System3.8 SaveData(c)ALICE-SOFT")
                return SaveFormat.System38SaveData;
            throw new InvalidDataException("不支持的存档签名：" + signature);
        }

        private void ParseStack(List<DataRegion> regions)
        {
            EnsureRegionHeader(StackOffset, "调用栈");
            StackByteSize = ReadInt32(StackOffset);
            if (StackByteSize < 0)
                throw new InvalidDataException("调用栈长度无效。");
            EnsureRange(StackOffset, RegionHeaderSize + (long)StackByteSize, "调用栈");
            regions.Add(new DataRegion(StackOffset, StackOffset + RegionHeaderSize + StackByteSize, "调用栈"));
        }

        private void ParseStringVars(List<DataRegion> regions)
        {
            EnsureRegionHeader(StringVarsOffsetValue, "字符串变量");
            StringVarsByteSize = ReadInt32(StringVarsOffsetValue);
            StringVarsCount = ReadInt32(StringVarsOffsetValue + 4);
            StringVarsMaxLength = ReadInt32(StringVarsOffsetValue + 8);
            if (StringVarsByteSize < 0 || StringVarsCount < 0 || StringVarsMaxLength < 0)
                throw new InvalidDataException("字符串变量区头部无效。");

            long dataStart = (long)StringVarsOffsetValue + RegionHeaderSize;
            EnsureRange(StringVarsOffsetValue, RegionHeaderSize + (long)StringVarsByteSize, "字符串变量");

            int cursor = checked((int)dataStart);
            int end = checked((int)(dataStart + StringVarsByteSize));
            for (int index = 0; index < StringVarsCount; index++)
            {
                int zero = FindZero(cursor, end);
                if (zero < 0)
                    throw new InvalidDataException("字符串变量区中的字符串数量或长度不匹配。");
                cursor = zero + 1;
            }
            if (cursor != end)
                throw new InvalidDataException("字符串变量区存在未声明的额外字节。");

            regions.Add(new DataRegion(StringVarsOffsetValue, end, "字符串变量"));
        }

        private void ParsePages(List<DataRegion> regions)
        {
            for (int pageNumber = 0; pageNumber < VarSysCount; pageNumber++)
            {
                int offset = ReadInt32(VarSysOffset + pageNumber * 4);
                if (offset == 0)
                    continue;

                EnsureRegionHeader(offset, "变量页 " + pageNumber);
                int size = ReadInt32(offset);
                int storedPageNumber = ReadInt32(offset + 4);
                if (storedPageNumber != pageNumber)
                    throw new InvalidDataException(String.Format(
                        "变量页 {0} 的页号字段为 {1}。", pageNumber, storedPageNumber));
                if (size < 0 || (size & 1) != 0)
                    throw new InvalidDataException(String.Format(
                        "变量页 {0} 的长度无效：{1}。", pageNumber, size));

                EnsureRange(offset, RegionHeaderSize + (long)size, "变量页 " + pageNumber);
                SavePageInfo page = new SavePageInfo(pageNumber, offset, size);
                pages.Add(pageNumber, page);
                regions.Add(new DataRegion(
                    offset,
                    offset + RegionHeaderSize + size,
                    "变量页 " + pageNumber));
            }
        }

        private void ValidateRegions(List<DataRegion> regions)
        {
            regions.Sort(delegate(DataRegion left, DataRegion right)
            {
                int compared = left.Start.CompareTo(right.Start);
                if (compared != 0)
                    return compared;
                return left.End.CompareTo(right.End);
            });

            for (int index = 1; index < regions.Count; index++)
            {
                DataRegion previous = regions[index - 1];
                DataRegion current = regions[index];
                if (current.Start < previous.End)
                    throw new InvalidDataException(String.Format(
                        "{0} 与 {1} 的存储区域重叠。", previous.Name, current.Name));
            }
        }

        private void DetectFooter(List<DataRegion> regions)
        {
            if (data.Length >= 4)
            {
                int markerOffset = data.Length - 4;
                if (ReadAscii(markerOffset, 4) == "XS35")
                {
                    HasXs35Marker = true;
                    return;
                }
            }

            if (data.Length >= RegionHeaderSize && ReadAscii(data.Length - 4, 4) == "INFS")
            {
                int sizeOffset = data.Length - 8;
                FooterStackByteSize = ReadInt32(sizeOffset);
                if (FooterStackByteSize >= 0)
                {
                    long markerOffsetLong = (long)sizeOffset - FooterStackByteSize - 4L;
                    if (markerOffsetLong >= 260)
                    {
                        int markerOffset = (int)markerOffsetLong;
                        bool allPadding = true;
                        for (int index = markerOffset - 256; index < markerOffset; index++)
                        {
                            if (data[index] != 0xff)
                            {
                                allPadding = false;
                                break;
                            }
                        }
                        if (allPadding && ReadAscii(markerOffset, 4) == "XS35")
                        {
                            HasXs35Marker = true;
                            HasSystem38StackFooter = true;
                            return;
                        }
                    }
                }
            }

            int xs35Offset = FindMarker("XS35");
            if (xs35Offset >= 0)
            {
                bool hasPadding = xs35Offset >= 256;
                for (int index = xs35Offset - 256; hasPadding && index < xs35Offset; index++)
                {
                    if (data[index] != 0xff)
                        hasPadding = false;
                }
                HasXs35Marker = hasPadding;
            }
        }

        private int FindMarker(string marker)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(marker);
            int end = data.Length - bytes.Length;
            for (int offset = HeaderSize; offset <= end; offset++)
            {
                bool matches = true;
                for (int index = 0; index < bytes.Length; index++)
                {
                    if (data[offset + index] != bytes[index])
                    {
                        matches = false;
                        break;
                    }
                }
                if (matches)
                    return offset;
            }
            return -1;
        }

        private int FindZero(int start, int end)
        {
            for (int offset = start; offset < end; offset++)
            {
                if (data[offset] == 0)
                    return offset;
            }
            return -1;
        }

        private void EnsureRegionHeader(int offset, string name)
        {
            EnsureRange(offset, RegionHeaderSize, name + " 头部");
        }

        private void EnsureRange(int offset, long length, string name)
        {
            if (offset < HeaderSize || length < 0 || (long)offset + length > data.Length)
                throw new InvalidDataException(name + " 的偏移或长度越界。");
        }

        private int ReadInt32(int offset)
        {
            if (offset < 0 || (long)offset + 4 > data.Length)
                throw new InvalidDataException("读取 32 位字段时越界。");
            return data[offset]
                | (data[offset + 1] << 8)
                | (data[offset + 2] << 16)
                | (data[offset + 3] << 24);
        }

        private string ReadFixedAscii(int offset, int length)
        {
            int end = offset + length;
            int stringEnd = offset;
            while (stringEnd < end && data[stringEnd] != 0)
                stringEnd++;
            return Encoding.ASCII.GetString(data, offset, stringEnd - offset);
        }

        private string ReadAscii(int offset, int length)
        {
            return Encoding.ASCII.GetString(data, offset, length);
        }

        private sealed class DataRegion
        {
            public readonly int Start;
            public readonly int End;
            public readonly string Name;

            public DataRegion(int start, int end, string name)
            {
                Start = start;
                End = end;
                Name = name;
            }
        }
    }
}

