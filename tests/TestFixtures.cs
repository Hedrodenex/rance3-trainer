using System;
using System.IO;
using System.Text;

namespace R3Trainer.Tests
{
    internal static class TestFixtures
    {
        public const int ValueCount = 65537;

        public static byte[] BuildSystem38Save()
        {
            const int stackOffset = 0x1000;
            const int stringOffset = 0x1010;
            const int pageOffset = 0x1020;
            const int pageSize = ValueCount * 2;
            const int footerSize = 256 + 4 + 4 + 4;

            byte[] bytes = new byte[pageOffset + 16 + pageSize + footerSize];
            CopyAscii("System3.8 SaveData(c)ALICE-SOFT", bytes, 0);
            WriteInt32(bytes, 0x20, 0x350200);
            WriteInt32(bytes, 0x50, 5);
            WriteInt32(bytes, 0x54, 517);
            WriteInt32(bytes, 0x860, stackOffset);
            WriteInt32(bytes, 0x864, stringOffset);
            WriteInt32(bytes, 0x870, pageOffset);

            WriteInt32(bytes, stackOffset, 0);
            WriteInt32(bytes, stringOffset, 0);
            WriteInt32(bytes, stringOffset + 4, 0);
            WriteInt32(bytes, stringOffset + 8, 0);
            WriteInt32(bytes, stringOffset + 12, 0);

            WriteInt32(bytes, pageOffset, pageSize);
            WriteInt32(bytes, pageOffset + 4, 0);
            SetValue(bytes, pageOffset, 93, 256);
            SetValue(bytes, pageOffset, 94, 1);
            SetValue(bytes, pageOffset, 95, 70);
            SetValue(bytes, pageOffset, 96, 70);
            SetValue(bytes, pageOffset, 97, 90);
            SetValue(bytes, pageOffset, 98, 90);
            SetValue(bytes, pageOffset, 99, 0);
            SetValue(bytes, pageOffset, 100, 10);
            SetValue(bytes, pageOffset, 107, 34);
            SetValue(bytes, pageOffset, 108, 34);
            SetValue(bytes, pageOffset, 109, 90);
            SetValue(bytes, pageOffset, 110, 90);
            SetValue(bytes, pageOffset, 111, 0);
            SetValue(bytes, pageOffset, 112, 10);
            SetValue(bytes, pageOffset, 117, 1);
            SetValue(bytes, pageOffset, 119, 95);
            SetValue(bytes, pageOffset, 120, 425);
            SetValue(bytes, pageOffset, 121, 0);
            SetValue(bytes, pageOffset, 122, 25);
            SetValue(bytes, pageOffset, 132, 0);
            SetValue(bytes, pageOffset, 134, 84);
            SetValue(bytes, pageOffset, 135, 240);
            SetValue(bytes, pageOffset, 136, 0);
            SetValue(bytes, pageOffset, 137, 35);
            SetValue(bytes, pageOffset, 142, 0);
            SetValue(bytes, pageOffset, 144, 60);
            SetValue(bytes, pageOffset, 145, 120);
            SetValue(bytes, pageOffset, 146, 0);
            SetValue(bytes, pageOffset, 147, 20);
            SetValue(bytes, pageOffset, 152, 0);
            SetValue(bytes, pageOffset, 154, 25);
            SetValue(bytes, pageOffset, 155, 35);
            SetValue(bytes, pageOffset, 156, 0);
            SetValue(bytes, pageOffset, 157, 5);
            SetValue(bytes, pageOffset, 163, 0);
            SetValue(bytes, pageOffset, 165, 138);
            SetValue(bytes, pageOffset, 166, 236);
            SetValue(bytes, pageOffset, 167, 0);
            SetValue(bytes, pageOffset, 168, 36);
            SetValue(bytes, pageOffset, 174, 0);
            SetValue(bytes, pageOffset, 176, 160);
            SetValue(bytes, pageOffset, 177, 198);
            SetValue(bytes, pageOffset, 178, 0);
            SetValue(bytes, pageOffset, 179, 28);
            SetValue(bytes, pageOffset, 190, 5);
            SetValue(bytes, pageOffset, 31, 8);
            SetValue(bytes, pageOffset, 202, 30);
            SetValue(bytes, pageOffset, 101, 1);
            SetValue(bytes, pageOffset, 102, 5);
            SetValue(bytes, pageOffset, 103, 10);
            SetValue(bytes, pageOffset, 104, 1);
            SetValue(bytes, pageOffset, 105, 5);
            SetValue(bytes, pageOffset, 106, 1);
            SetValue(bytes, pageOffset, 113, 1);
            SetValue(bytes, pageOffset, 114, 5);
            SetValue(bytes, pageOffset, 115, 1);
            SetValue(bytes, pageOffset, 116, 10);
            SetValue(bytes, pageOffset, 123, 1);
            SetValue(bytes, pageOffset, 124, 3);
            SetValue(bytes, pageOffset, 125, 5);
            SetValue(bytes, pageOffset, 126, 1);
            SetValue(bytes, pageOffset, 127, 7);
            SetValue(bytes, pageOffset, 138, 1);
            SetValue(bytes, pageOffset, 139, 5);
            SetValue(bytes, pageOffset, 140, 1);
            SetValue(bytes, pageOffset, 141, 7);
            SetValue(bytes, pageOffset, 148, 1);
            SetValue(bytes, pageOffset, 149, 5);
            SetValue(bytes, pageOffset, 150, 1);
            SetValue(bytes, pageOffset, 151, 7);
            SetValue(bytes, pageOffset, 158, 1);
            SetValue(bytes, pageOffset, 159, 3);
            SetValue(bytes, pageOffset, 160, 5);
            SetValue(bytes, pageOffset, 161, 1);
            SetValue(bytes, pageOffset, 162, 7);
            SetValue(bytes, pageOffset, 169, 1);
            SetValue(bytes, pageOffset, 170, 5);
            SetValue(bytes, pageOffset, 171, 5);
            SetValue(bytes, pageOffset, 172, 1);
            SetValue(bytes, pageOffset, 173, 7);
            SetValue(bytes, pageOffset, 180, 4);
            SetValue(bytes, pageOffset, 181, 22);
            SetValue(bytes, pageOffset, 182, 15);
            SetValue(bytes, pageOffset, 183, 4);
            SetValue(bytes, pageOffset, 184, 15);

            int cursor = pageOffset + 16 + pageSize;
            for (int index = 0; index < 256; index++)
                bytes[cursor++] = 0xff;
            CopyAscii("XS35", bytes, cursor);
            cursor += 4;
            WriteInt32(bytes, cursor, 0);
            cursor += 4;
            CopyAscii("INFS", bytes, cursor);
            return bytes;
        }

        public static void WriteUInt16(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xff);
            bytes[offset + 1] = (byte)((value >> 8) & 0xff);
        }

        public static void SetValue(byte[] bytes, int pageOffset, int index, int value)
        {
            WriteUInt16(bytes, pageOffset + 16 + index * 2, value);
        }

        private static void WriteInt32(byte[] bytes, int offset, int value)
        {
            bytes[offset] = (byte)(value & 0xff);
            bytes[offset + 1] = (byte)((value >> 8) & 0xff);
            bytes[offset + 2] = (byte)((value >> 16) & 0xff);
            bytes[offset + 3] = (byte)((value >> 24) & 0xff);
        }

        private static void CopyAscii(string text, byte[] bytes, int offset)
        {
            byte[] source = Encoding.ASCII.GetBytes(text);
            Array.Copy(source, 0, bytes, offset, source.Length);
        }
    }
}

