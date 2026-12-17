using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using R3Trainer.Core;

namespace R3Trainer.Check
{
    internal sealed class CandidateVariable
    {
        public readonly int Index;
        public readonly string Name;
        public readonly string EvidenceLevel;

        public CandidateVariable(int index, string name, string evidenceLevel)
        {
            Index = index;
            Name = name;
            EvidenceLevel = evidenceLevel;
        }
    }

    internal sealed class ParsedArguments
    {
        public string Command { get; private set; }
        public IList<string> Positionals { get; private set; }
        public int MaxChanges { get; private set; }
        public int PageNumber { get; private set; }
        public bool ShowHelp { get; private set; }

        internal ParsedArguments(
            string command,
            IList<string> positionals,
            int maxChanges,
            int pageNumber,
            bool showHelp)
        {
            Command = command;
            Positionals = new List<string>(positionals).AsReadOnly();
            MaxChanges = maxChanges;
            PageNumber = pageNumber;
            ShowHelp = showHelp;
        }
    }

    internal static class Program
    {
        private static readonly CandidateVariable[] Candidates =
        {
            new CandidateVariable(93, "金钱", "静态确认"),
            new CandidateVariable(94, "兰斯：入队/存在标记", "静态确认"),
            new CandidateVariable(95, "兰斯：当前 HP", "静态确认"),
            new CandidateVariable(96, "兰斯：HP 上限/显示值", "静态确认"),
            new CandidateVariable(97, "兰斯：当前 SP", "静态确认"),
            new CandidateVariable(98, "兰斯：SP 上限/显示值", "静态确认"),
            new CandidateVariable(99, "兰斯：经验", "静态确认"),
            new CandidateVariable(100, "兰斯：等级", "静态确认"),
            new CandidateVariable(107, "希露：当前 HP", "静态确认"),
            new CandidateVariable(108, "希露：HP 上限/显示值", "静态确认"),
            new CandidateVariable(109, "希露：当前 SP", "静态确认"),
            new CandidateVariable(110, "希露：SP 上限/显示值", "静态确认"),
            new CandidateVariable(111, "希露：经验", "静态确认"),
            new CandidateVariable(112, "希露：等级", "静态确认"),
            new CandidateVariable(117, "加奈美：入队/存在标记", "静态确认"),
            new CandidateVariable(119, "加奈美：当前 HP", "静态确认"),
            new CandidateVariable(120, "加奈美：当前 SP", "静态确认"),
            new CandidateVariable(121, "加奈美：经验", "静态确认"),
            new CandidateVariable(122, "加奈美：等级", "静态确认"),
            new CandidateVariable(132, "志津香：入队/存在标记", "静态确认"),
            new CandidateVariable(134, "志津香：当前 HP", "静态确认"),
            new CandidateVariable(135, "志津香：当前 SP", "静态确认"),
            new CandidateVariable(136, "志津香：经验", "静态确认"),
            new CandidateVariable(137, "志津香：等级", "静态确认"),
            new CandidateVariable(142, "赛尔：入队/存在标记", "静态确认"),
            new CandidateVariable(144, "赛尔：当前 HP", "静态确认"),
            new CandidateVariable(145, "赛尔：当前 SP", "静态确认"),
            new CandidateVariable(146, "赛尔：经验", "静态确认"),
            new CandidateVariable(147, "赛尔：等级", "静态确认"),
            new CandidateVariable(152, "莉娅：入队/存在标记", "静态确认"),
            new CandidateVariable(154, "莉娅：当前 HP", "静态确认"),
            new CandidateVariable(155, "莉娅：当前 SP", "静态确认"),
            new CandidateVariable(156, "莉娅：经验", "静态确认"),
            new CandidateVariable(157, "莉娅：等级", "静态确认"),
            new CandidateVariable(163, "玛丽斯：入队/存在标记", "静态确认"),
            new CandidateVariable(165, "玛丽斯：当前 HP", "静态确认"),
            new CandidateVariable(166, "玛丽斯：当前 SP", "静态确认"),
            new CandidateVariable(167, "玛丽斯：经验", "静态确认"),
            new CandidateVariable(168, "玛丽斯：等级", "静态确认"),
            new CandidateVariable(174, "美莉：入队/存在标记", "静态确认"),
            new CandidateVariable(176, "美莉：当前 HP", "静态确认"),
            new CandidateVariable(177, "美莉：当前 SP", "静态确认"),
            new CandidateVariable(178, "美莉：经验", "静态确认"),
            new CandidateVariable(179, "美莉：等级", "静态确认"),
            new CandidateVariable(190, "消耗品：世色癌", "静态确认"),
            new CandidateVariable(192, "消耗品：龙角惨", "静态确认"),
            new CandidateVariable(194, "地图编号（只读）", "静态确认"),
            new CandidateVariable(210, "剧情阶段汇总（只读）", "静态确认"),
            new CandidateVariable(217, "消耗品：回归木", "静态确认"),
            new CandidateVariable(261, "消耗品：世色癌２", "静态确认"),
            new CandidateVariable(262, "消耗品：世色癌３", "静态确认"),
            new CandidateVariable(382, "消耗品：Ｖ３爆弹", "静态确认"),
            new CandidateVariable(383, "消耗品：Ｖ５爆弹", "静态确认"),
            new CandidateVariable(385, "消耗品：女孩咒缚", "静态确认")
        };

        private static int Main(string[] args)
        {
            ParsedArguments parsed;
            string error;
            if (!TryParseArguments(args, out parsed, out error))
            {
                Console.Error.WriteLine("参数错误：" + error);
                PrintUsage();
                return 2;
            }
            if (parsed.ShowHelp)
            {
                PrintUsage();
                return 0;
            }

            try
            {
                if (parsed.Command == "--selftest")
                    return RunSelfTest();
                if (parsed.Command == "inspect")
                    return Inspect(parsed.Positionals[0]);
                if (parsed.Command == "roundtrip")
                    return RoundTrip(parsed.Positionals[0]);
                if (parsed.Command == "diff")
                {
                    return Diff(
                        parsed.Positionals[0],
                        parsed.Positionals[1],
                        parsed.MaxChanges);
                }
                if (parsed.Command == "nonzero")
                {
                    return NonZero(
                        parsed.Positionals[0],
                        parsed.PageNumber);
                }

                PrintUsage();
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("FAILED: " + ex.Message);
                return 1;
            }
        }

        private static bool TryParseArguments(
            string[] args,
            out ParsedArguments parsed,
            out string error)
        {
            parsed = null;
            error = String.Empty;
            if (args == null || args.Length == 0)
            {
                error = "缺少命令。";
                return false;
            }

            string command = null;
            List<string> positionals = new List<string>();
            bool endOfOptions = false;
            bool showHelp = false;
            bool maxSpecified = false;
            int maxChanges = 200;
            int pageNumber = -1;

            for (int index = 0; index < args.Length; index++)
            {
                string argument = args[index];
                if (argument == null)
                {
                    error = "参数不能为空。";
                    return false;
                }

                if (!endOfOptions)
                {
                    if (argument == "--")
                    {
                        endOfOptions = true;
                        continue;
                    }
                    if (argument == "--help" || argument == "-h")
                    {
                        showHelp = true;
                        continue;
                    }
                    if (argument == "--selftest" && command == null)
                    {
                        command = argument;
                        continue;
                    }
                    if (argument == "--max" ||
                        argument.StartsWith("--max=", StringComparison.Ordinal))
                    {
                        if (maxSpecified)
                        {
                            error = "重复指定 --max。";
                            return false;
                        }

                        string valueText;
                        if (argument == "--max")
                        {
                            if (index + 1 >= args.Length)
                            {
                                error = "--max 缺少值。";
                                return false;
                            }
                            valueText = args[++index];
                        }
                        else
                        {
                            valueText = argument.Substring("--max=".Length);
                        }

                        if (String.IsNullOrEmpty(valueText) ||
                            !Int32.TryParse(
                                valueText,
                                NumberStyles.None,
                                CultureInfo.InvariantCulture,
                                out maxChanges) ||
                            maxChanges <= 0)
                        {
                            error = "--max 必须是正整数。";
                            return false;
                        }
                        maxSpecified = true;
                        continue;
                    }
                    if (argument.StartsWith("--", StringComparison.Ordinal))
                    {
                        error = "未知选项：" + argument;
                        return false;
                    }
                }

                if (command == null)
                    command = argument;
                else
                    positionals.Add(argument);
            }

            if (showHelp)
            {
                parsed = new ParsedArguments(String.Empty, positionals, 200, -1, true);
                return true;
            }
            if (String.IsNullOrEmpty(command))
            {
                error = "缺少命令。";
                return false;
            }

            if (command == "--selftest")
            {
                if (maxSpecified)
                {
                    error = "--selftest 不接受 --max。";
                    return false;
                }
                if (positionals.Count != 0)
                {
                    error = "--selftest 不接受额外参数。";
                    return false;
                }
            }
            else if (command == "inspect" || command == "roundtrip")
            {
                if (maxSpecified)
                {
                    error = command + " 不接受 --max。";
                    return false;
                }
                if (positionals.Count != 1)
                {
                    error = command + " 需要一个存档路径。";
                    return false;
                }
            }
            else if (command == "nonzero")
            {
                if (maxSpecified)
                {
                    error = "nonzero 不接受 --max。";
                    return false;
                }
                if (positionals.Count < 1 || positionals.Count > 2)
                {
                    error = "nonzero 需要一个存档路径和可选页号。";
                    return false;
                }
                if (positionals.Count == 2)
                {
                    if (!Int32.TryParse(
                        positionals[1],
                        NumberStyles.None,
                        CultureInfo.InvariantCulture,
                        out pageNumber) ||
                        pageNumber < 0 ||
                        pageNumber > 255)
                    {
                        error = "页号必须是 0 到 255 的整数。";
                        return false;
                    }
                }
            }
            else if (command == "diff")
            {
                if (positionals.Count != 2)
                {
                    error = "diff 需要两个存档路径。";
                    return false;
                }
            }
            else
            {
                error = "未知命令：" + command;
                return false;
            }

            parsed = new ParsedArguments(
                command,
                positionals,
                maxChanges,
                pageNumber,
                false);
            return true;
        }

        private static int Inspect(string path)
        {
            SaveContainer save = SaveContainer.Load(path);
            Console.WriteLine("file=" + Path.GetFileName(path));
            Console.WriteLine("length=" + save.Length);
            Console.WriteLine("format=" + save.Format);
            Console.WriteLine("signature=" + save.Signature);
            Console.WriteLine("version=0x" + save.Version.ToString("X8", CultureInfo.InvariantCulture));
            Console.WriteLine("gameName=" + save.GameName);
            Console.WriteLine("scenePage=" + save.ScenePage);
            Console.WriteLine("sceneIndex=" + save.SceneIndex);
            Console.WriteLine("stackOffset=0x" + save.StackOffset.ToString("X", CultureInfo.InvariantCulture));
            Console.WriteLine("stackBytes=" + save.StackByteSize);
            Console.WriteLine("stringVarsOffset=0x" + save.StringVarsOffsetValue.ToString("X", CultureInfo.InvariantCulture));
            Console.WriteLine("stringVarsBytes=" + save.StringVarsByteSize);
            Console.WriteLine("stringVarsCount=" + save.StringVarsCount);
            Console.WriteLine("stringVarsMaxLength=" + save.StringVarsMaxLength);
            Console.WriteLine("hasXs35Marker=" + (save.HasXs35Marker ? "yes" : "no"));
            Console.WriteLine("hasSystem38StackFooter=" + (save.HasSystem38StackFooter ? "yes" : "no"));
            Console.WriteLine("footerStackBytes=" + save.FooterStackByteSize);
            Console.WriteLine("pages=" + CountPages(save));
            foreach (SavePageInfo page in save.Pages)
            {
                Console.WriteLine("page[{0}]=offset 0x{1:X}, values {2}, bytes {3}",
                    page.PageNumber,
                    page.Offset,
                    page.ValueCount,
                    page.ByteSize);
            }

            SavePageInfo pageZero;
            if (save.TryGetPage(0, out pageZero))
            {
                Console.WriteLine("candidates=script evidence; write-back runtime verification pending");
                foreach (CandidateVariable candidate in Candidates)
                {
                    if (candidate.Index < pageZero.ValueCount)
                    {
                        Console.WriteLine("VAR{0}={1} [{2}; {3}]",
                            candidate.Index,
                            save.GetValue(0, candidate.Index),
                            candidate.Name,
                            candidate.EvidenceLevel);
                    }
                }
            }
            return 0;
        }

        private static int RoundTrip(string path)
        {
            byte[] original = File.ReadAllBytes(path);
            SaveContainer save = SaveContainer.FromBytes(original);
            byte[] emitted = save.ToArray();
            if (!BytesEqual(original, emitted))
                throw new InvalidDataException("无改动回读后字节不一致。");
            Console.WriteLine("roundtrip=OK");
            Console.WriteLine("sha256=" + Sha256(original));
            return 0;
        }

        private static int NonZero(string path, int pageNumber)
        {
            SaveContainer save = SaveContainer.Load(path);
            if (pageNumber < 0)
                pageNumber = 0;

            SavePageInfo page;
            if (!save.TryGetPage(pageNumber, out page))
            {
                Console.WriteLine("page[" + pageNumber + "]=absent");
                return 0;
            }

            List<KeyValuePair<int, ushort>> values = save.GetNonZeroValues(pageNumber);
            Console.WriteLine("page=" + pageNumber);
            Console.WriteLine("nonzero=" + values.Count);
            Dictionary<int, CandidateVariable> labels = BuildCandidateMap();
            foreach (KeyValuePair<int, ushort> item in values)
            {
                CandidateVariable label;
                if (labels.TryGetValue(item.Key, out label))
                    Console.WriteLine("VAR{0}={1} [{2}]", item.Key, item.Value, label.Name);
                else
                    Console.WriteLine("VAR{0}={1}", item.Key, item.Value);
            }
            return 0;
        }

        private static int Diff(string leftPath, string rightPath, int maxChanges)
        {
            SaveContainer left = SaveContainer.Load(leftPath);
            SaveContainer right = SaveContainer.Load(rightPath);
            Console.WriteLine("leftFormat=" + left.Format);
            Console.WriteLine("rightFormat=" + right.Format);
            Console.WriteLine("leftScene=" + left.ScenePage + ":" + left.SceneIndex);
            Console.WriteLine("rightScene=" + right.ScenePage + ":" + right.SceneIndex);

            Dictionary<int, CandidateVariable> labels = BuildCandidateMap();
            int emitted = 0;
            int total = 0;
            for (int pageNumber = 0; pageNumber < SaveContainer.VarSysCount; pageNumber++)
            {
                SavePageInfo leftPage;
                SavePageInfo rightPage;
                bool hasLeft = left.TryGetPage(pageNumber, out leftPage);
                bool hasRight = right.TryGetPage(pageNumber, out rightPage);
                if (!hasLeft && !hasRight)
                    continue;
                if (hasLeft != hasRight)
                {
                    total++;
                    if (emitted < maxChanges)
                    {
                        Console.WriteLine("page[{0}]={1} -> {2}",
                            pageNumber,
                            hasLeft ? "present" : "absent",
                            hasRight ? "present" : "absent");
                        emitted++;
                    }
                    continue;
                }

                int count = Math.Max(leftPage.ValueCount, rightPage.ValueCount);
                for (int index = 0; index < count; index++)
                {
                    bool inLeft = index < leftPage.ValueCount;
                    bool inRight = index < rightPage.ValueCount;
                    ushort leftValue = inLeft ? left.GetValue(pageNumber, index) : (ushort)0;
                    ushort rightValue = inRight ? right.GetValue(pageNumber, index) : (ushort)0;
                    if (inLeft == inRight && leftValue == rightValue)
                        continue;

                    total++;
                    if (emitted >= maxChanges)
                        continue;
                    CandidateVariable label;
                    string suffix = pageNumber == 0 && labels.TryGetValue(index, out label)
                        ? " [" + label.Name + "]"
                        : "";
                    Console.WriteLine("page[{0}].VAR{1}: {2} -> {3}{4}",
                        pageNumber,
                        index,
                        inLeft ? leftValue.ToString(CultureInfo.InvariantCulture) : "<absent>",
                        inRight ? rightValue.ToString(CultureInfo.InvariantCulture) : "<absent>",
                        suffix);
                    emitted++;
                }
            }

            Console.WriteLine("differences=" + total);
            Console.WriteLine("shown=" + emitted);
            if (total > emitted)
                Console.WriteLine("truncated=yes; use --max N to increase the display limit");
            return 0;
        }

        private static int RunSelfTest()
        {
            SaveFormat[] formats =
            {
                SaveFormat.XSystem35SavaData,
                SaveFormat.System35SaveData,
                SaveFormat.System38SaveData
            };

            foreach (SaveFormat format in formats)
            {
                byte[] bytes = BuildSyntheticSave(format);
                SaveContainer save = SaveContainer.FromBytes(bytes);
                if (save.Format != format)
                    throw new InvalidDataException("格式识别失败：" + format);
                if (save.GameName != "RANCE3")
                    throw new InvalidDataException("gameName 解析失败：" + format);
                if (save.GetValue(0, 93) != 777)
                    throw new InvalidDataException("金钱候选值解析失败：" + format);
                if (save.GetValue(0, 545) != 42)
                    throw new InvalidDataException("高索引变量解析失败：" + format);
                SavePageInfo pageZero;
                save.TryGetPage(0, out pageZero);
                if (pageZero.ValueCount != 65537)
                    throw new InvalidDataException("65537 个值的大变量页解析失败：" + format);
                if (format == SaveFormat.System38SaveData &&
                    (!save.HasSystem38StackFooter || save.FooterStackByteSize != 4))
                    throw new InvalidDataException("System3.8 尾部识别失败。");
                if (format != SaveFormat.System38SaveData && save.HasSystem38StackFooter)
                    throw new InvalidDataException("非 System3.8 存档被误判为带栈尾部。");

                byte[] before = save.ToArray();
                if (!BytesEqual(bytes, before))
                    throw new InvalidDataException("解析后无改动字节不一致：" + format);

                SavePageInfo page;
                save.TryGetPage(0, out page);
                save.SetValue(0, 93, 4321);
                byte[] after = save.ToArray();
                int firstChanged = page.ValueOffset + 93 * 2;
                for (int index = 0; index < before.Length; index++)
                {
                    bool shouldDiffer = index == firstChanged || index == firstChanged + 1;
                    bool differs = before[index] != after[index];
                    if (differs != shouldDiffer)
                        throw new InvalidDataException("单值修改影响了非目标字节：" + format);
                }

                SaveContainer reloaded = SaveContainer.FromBytes(after);
                if (reloaded.GetValue(0, 93) != 4321)
                    throw new InvalidDataException("修改后复读失败：" + format);
                if (reloaded.GetValue(0, 95) != 70)
                    throw new InvalidDataException("相邻变量被意外修改：" + format);
            }

            byte[] valid = BuildSyntheticSave(SaveFormat.System38SaveData);
            ExpectInvalid(valid, delegate(byte[] value) { value[0] = (byte)'X'; }, "坏签名");
            ExpectInvalid(valid, delegate(byte[] value) { WriteInt32(value, 0x20, 0x350100); }, "坏版本");
            ExpectInvalid(valid, delegate(byte[] value) { WriteInt32(value, SaveContainer.VarSysOffset, value.Length - 4); }, "越界变量页");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int pageOffset = ReadInt32(value, SaveContainer.VarSysOffset);
                WriteInt32(value, pageOffset, ReadInt32(value, pageOffset) + 1);
            }, "奇数变量页长度");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int pageOffset = ReadInt32(value, SaveContainer.VarSysOffset);
                WriteInt32(value, pageOffset + 4, 7);
            }, "错误页号");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int stringOffset = ReadInt32(value, SaveContainer.StringVarsOffset);
                WriteInt32(value, stringOffset + 4, 2);
            }, "字符串数量不匹配");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                WriteInt32(value, SaveContainer.StackInfoOffset, Int32.MaxValue);
            }, "极端调用栈偏移");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                WriteInt32(value, SaveContainer.StackInfoOffset, SaveContainer.HeaderSize);
                WriteInt32(value, SaveContainer.HeaderSize, Int32.MaxValue);
            }, "极端调用栈长度");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int stringOffset = ReadInt32(value, SaveContainer.StringVarsOffset);
                WriteInt32(value, stringOffset, Int32.MaxValue);
            }, "极端字符串区长度");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int pageOffset = ReadInt32(value, SaveContainer.VarSysOffset);
                WriteInt32(value, pageOffset, Int32.MaxValue - 1);
            }, "极端变量页长度");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                WriteInt32(value, SaveContainer.VarSysOffset, Int32.MaxValue);
            }, "极端变量页偏移");
            ExpectInvalid(valid, delegate(byte[] value)
            {
                int stringOffset = ReadInt32(value, SaveContainer.StringVarsOffset);
                WriteInt32(value, SaveContainer.StackInfoOffset, stringOffset);
            }, "调用栈与字符串区重叠");

            RunCliParserSelfTests();
            Console.WriteLine("parser=OK");
            Console.WriteLine("byteIsolation=OK");
            Console.WriteLine("malformedInputs=OK");
            Console.WriteLine("cliParser=OK");
            Console.WriteLine("selftest=OK");
            return 0;
        }

        private static void RunCliParserSelfTests()
        {
            AssertDiffParse(
                new[] { "diff", "left.asd", "right.asd" },
                200,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "diff", "left.asd", "right.asd", "--max", "5" },
                5,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "diff", "--max", "5", "left.asd", "right.asd" },
                5,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "diff", "left.asd", "--max", "5", "right.asd" },
                5,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "--max", "5", "diff", "left.asd", "right.asd" },
                5,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "diff", "--max=5", "left.asd", "right.asd" },
                5,
                "left.asd",
                "right.asd");
            AssertDiffParse(
                new[] { "diff", "--", "left.asd", "--right.asd" },
                200,
                "left.asd",
                "--right.asd");

            ParsedArguments parsed;
            string error;
            if (!TryParseArguments(
                new[] { "nonzero", "save.asd", "7" },
                out parsed,
                out error) ||
                parsed.Command != "nonzero" ||
                parsed.PageNumber != 7 ||
                parsed.Positionals.Count != 2)
            {
                throw new InvalidDataException("参数解析未识别 nonzero 页号：" + error);
            }
            if (!TryParseArguments(
                new[] { "diff", "--help" },
                out parsed,
                out error) ||
                !parsed.ShowHelp)
            {
                throw new InvalidDataException("参数解析未识别 --help。");
            }
            if (!TryParseArguments(
                new[] { "--selftest" },
                out parsed,
                out error) ||
                parsed.Command != "--selftest")
            {
                throw new InvalidDataException("参数解析未识别 --selftest。");
            }

            ExpectParseFailure(new string[0], "缺少命令");
            ExpectParseFailure(new[] { "unknown" }, "未知命令");
            ExpectParseFailure(new[] { "inspect" }, "缺少存档");
            ExpectParseFailure(
                new[] { "inspect", "save.asd", "extra" },
                "多余位置参数");
            ExpectParseFailure(
                new[] { "inspect", "save.asd", "--max", "5" },
                "inspect 禁止 --max");
            ExpectParseFailure(
                new[] { "diff", "left.asd" },
                "diff 缺少右侧存档");
            ExpectParseFailure(
                new[] { "diff", "left.asd", "right.asd", "--max", "0" },
                "零 --max");
            ExpectParseFailure(
                new[] { "diff", "left.asd", "right.asd", "--max", "-1" },
                "负 --max");
            ExpectParseFailure(
                new[] { "diff", "left.asd", "right.asd", "--max" },
                "缺少 --max 值");
            ExpectParseFailure(
                new[]
                {
                    "diff", "left.asd", "right.asd", "--max", "5", "--max", "6"
                },
                "重复 --max");
            ExpectParseFailure(
                new[] { "diff", "left.asd", "right.asd", "--bogus" },
                "未知选项");
            ExpectParseFailure(
                new[] { "nonzero", "save.asd", "256" },
                "页号越界");
            ExpectParseFailure(
                new[] { "nonzero", "save.asd", "abc" },
                "非数字页号");
            ExpectParseFailure(
                new[] { "--selftest", "extra" },
                "--selftest 额外参数");
            ExpectParseFailure(
                new[] { "--selftest", "--max", "5" },
                "--selftest 非法选项");
        }

        private static void AssertDiffParse(
            string[] args,
            int expectedMax,
            string expectedLeft,
            string expectedRight)
        {
            ParsedArguments parsed;
            string error;
            if (!TryParseArguments(args, out parsed, out error))
                throw new InvalidDataException("diff 参数解析失败：" + error);
            if (parsed.Command != "diff" ||
                parsed.Positionals.Count != 2 ||
                parsed.Positionals[0] != expectedLeft ||
                parsed.Positionals[1] != expectedRight ||
                parsed.MaxChanges != expectedMax)
            {
                throw new InvalidDataException("diff 参数顺序或 --max 结果不稳定。");
            }
        }

        private static void ExpectParseFailure(string[] args, string name)
        {
            ParsedArguments parsed;
            string error;
            if (TryParseArguments(args, out parsed, out error))
                throw new InvalidDataException("参数解析应当拒绝：" + name);
            if (String.IsNullOrEmpty(error))
                throw new InvalidDataException("参数解析拒绝时未提供原因：" + name);
        }

        private static byte[] BuildSyntheticSave(SaveFormat format)
        {
            const int valueCount = 65537;
            const int stringOffset = SaveContainer.HeaderSize + 16;
            const int stringBytes = 3;
            const int pageOffset = stringOffset + 16 + stringBytes;
            int pageSize = valueCount * 2;
            int footerSize;
            if (format == SaveFormat.System38SaveData)
                footerSize = 256 + 4 + 4 + 4 + 4;
            else if (format == SaveFormat.System35SaveData)
                footerSize = 256 + 4;
            else
                footerSize = 0;

            byte[] data = new byte[pageOffset + 16 + pageSize + footerSize];
            string signature;
            if (format == SaveFormat.XSystem35SavaData)
                signature = "System3.5 SavaData(c)ALICE-SOFT";
            else if (format == SaveFormat.System35SaveData)
                signature = "System3.5 SaveData(c)ALICE-SOFT";
            else
                signature = "System3.8 SaveData(c)ALICE-SOFT";
            byte[] signatureBytes = Encoding.ASCII.GetBytes(signature);
            Array.Copy(signatureBytes, 0, data, 0, signatureBytes.Length);
            WriteInt32(data, 0x20, SaveContainer.SaveDataVersion);
            byte[] gameName = Encoding.ASCII.GetBytes("RANCE3");
            Array.Copy(gameName, 0, data, 0x24, gameName.Length);
            WriteInt32(data, SaveContainer.ScenePageOffset, 1);
            WriteInt32(data, SaveContainer.SceneIndexOffset, 123);
            WriteInt32(data, SaveContainer.StackInfoOffset, SaveContainer.HeaderSize);
            WriteInt32(data, SaveContainer.StringVarsOffset, stringOffset);
            WriteInt32(data, SaveContainer.VarSysOffset, pageOffset);

            WriteInt32(data, SaveContainer.HeaderSize, 0);
            WriteInt32(data, SaveContainer.HeaderSize + 4, 0);
            WriteInt32(data, SaveContainer.HeaderSize + 8, 0);
            WriteInt32(data, SaveContainer.HeaderSize + 12, 0);

            WriteInt32(data, stringOffset, stringBytes);
            WriteInt32(data, stringOffset + 4, 1);
            WriteInt32(data, stringOffset + 8, 0);
            WriteInt32(data, stringOffset + 12, 0);
            data[stringOffset + 16] = (byte)'o';
            data[stringOffset + 17] = (byte)'k';
            data[stringOffset + 18] = 0;

            WriteInt32(data, pageOffset, pageSize);
            WriteInt32(data, pageOffset + 4, 0);
            WriteInt32(data, pageOffset + 8, 0);
            WriteInt32(data, pageOffset + 12, 0);
            WriteUInt16(data, pageOffset + 16 + 93 * 2, 777);
            WriteUInt16(data, pageOffset + 16 + 95 * 2, 70);
            WriteUInt16(data, pageOffset + 16 + 190 * 2, 5);
            WriteUInt16(data, pageOffset + 16 + 545 * 2, 42);

            if (format != SaveFormat.XSystem35SavaData)
            {
                int cursor = pageOffset + 16 + pageSize;
                for (int index = 0; index < 256; index++)
                    data[cursor++] = 0xff;
                byte[] marker = Encoding.ASCII.GetBytes("XS35");
                Array.Copy(marker, 0, data, cursor, marker.Length);
                cursor += marker.Length;
                if (format == SaveFormat.System38SaveData)
                {
                    data[cursor] = 1;
                    data[cursor + 1] = 2;
                    data[cursor + 2] = 3;
                    data[cursor + 3] = 4;
                    cursor += 4;
                    WriteInt32(data, cursor, 4);
                    cursor += 4;
                    byte[] infs = Encoding.ASCII.GetBytes("INFS");
                    Array.Copy(infs, 0, data, cursor, infs.Length);
                }
            }
            return data;
        }

        private static void ExpectInvalid(byte[] original, Action<byte[]> mutate, string name)
        {
            byte[] copy = (byte[])original.Clone();
            mutate(copy);
            try
            {
                SaveContainer.FromBytes(copy);
            }
            catch (InvalidDataException)
            {
                return;
            }
            throw new InvalidDataException("畸形输入未被拒绝：" + name);
        }

        private static Dictionary<int, CandidateVariable> BuildCandidateMap()
        {
            Dictionary<int, CandidateVariable> result = new Dictionary<int, CandidateVariable>();
            foreach (CandidateVariable candidate in Candidates)
                result[candidate.Index] = candidate;
            return result;
        }

        private static int CountPages(SaveContainer save)
        {
            int count = 0;
            foreach (SavePageInfo unused in save.Pages)
                count++;
            return count;
        }

        private static bool BytesEqual(byte[] left, byte[] right)
        {
            if (left.Length != right.Length)
                return false;
            for (int index = 0; index < left.Length; index++)
            {
                if (left[index] != right[index])
                    return false;
            }
            return true;
        }

        private static string Sha256(byte[] bytes)
        {
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(bytes);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private static int ReadInt32(byte[] data, int offset)
        {
            return data[offset]
                | (data[offset + 1] << 8)
                | (data[offset + 2] << 16)
                | (data[offset + 3] << 24);
        }

        private static void WriteInt32(byte[] data, int offset, int value)
        {
            data[offset] = (byte)(value & 0xff);
            data[offset + 1] = (byte)((value >> 8) & 0xff);
            data[offset + 2] = (byte)((value >> 16) & 0xff);
            data[offset + 3] = (byte)((value >> 24) & 0xff);
        }

        private static void WriteUInt16(byte[] data, int offset, int value)
        {
            data[offset] = (byte)(value & 0xff);
            data[offset + 1] = (byte)((value >> 8) & 0xff);
        }

        private static void PrintUsage()
        {
            Console.WriteLine("R3Check - 兰斯3 存档只读检查器");
            Console.WriteLine("  R3Check --selftest");
            Console.WriteLine("  R3Check inspect <save.asd>");
            Console.WriteLine("  R3Check roundtrip <save.asd>");
            Console.WriteLine("  R3Check nonzero <save.asd> [page]");
            Console.WriteLine("  R3Check diff <left.asd> <right.asd> [--max N]");
            Console.WriteLine("  选项 --max N / --max=N 可位于命令和路径之间，-- 结束选项解析");
            Console.WriteLine("  R3Check --help");
        }
    }
}

