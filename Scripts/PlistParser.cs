using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml.Linq;
using Godot;
using FileAccess = Godot.FileAccess;

namespace BabyMonkey;

public static class PlistParser
{
    public static object Parse(string filePath)
    {
        if (string.IsNullOrEmpty(filePath) || !FileAccess.FileExists(filePath))
        {
            return null;
        }

        byte[] data = FileAccess.GetFileAsBytes(filePath);
        return ParseBytes(data);
    }

    public static object ParseBytes(byte[] data)
    {
        if (data == null || data.Length == 0)
        {
            return null;
        }

        if (data.Length >= 8 && Encoding.ASCII.GetString(data, 0, 8) == "bplist00")
        {
            return ParseBinaryPlist(data);
        }

        string text = Encoding.UTF8.GetString(data);
        return ParseText(text);
    }

    public static object ParseText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        XDocument doc = XDocument.Parse(text);
        XElement root = doc.Root;
        if (root == null)
        {
            return null;
        }

        XElement firstChild = null;
        foreach (XElement el in root.Elements())
        {
            firstChild = el;
            break;
        }

        if (firstChild == null)
        {
            return null;
        }

        return ParseElement(firstChild);
    }

    private static object ParseElement(XElement element)
    {
        string name = element.Name.LocalName;
        switch (name)
        {
            case "dict":
                Dictionary<string, object> dict = new Dictionary<string, object>(StringComparer.Ordinal);
                string currentKey = null;
                foreach (XElement child in element.Elements())
                {
                    if (child.Name.LocalName == "key")
                    {
                        currentKey = child.Value;
                    }
                    else if (currentKey != null)
                    {
                        dict[currentKey] = ParseElement(child);
                        currentKey = null;
                    }
                }
                return dict;

            case "array":
                List<object> list = new List<object>();
                foreach (XElement child in element.Elements())
                {
                    list.Add(ParseElement(child));
                }
                return list;

            case "string":
                return element.Value;

            case "integer":
                if (long.TryParse(element.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long lVal))
                {
                    return lVal;
                }
                return 0L;

            case "real":
                if (double.TryParse(element.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double dVal))
                {
                    return dVal;
                }
                return 0.0;

            case "true":
                return true;

            case "false":
                return false;

            case "data":
                try
                {
                    return Convert.FromBase64String(element.Value.Trim());
                }
                catch
                {
                    return Array.Empty<byte>();
                }

            case "date":
                if (DateTime.TryParse(element.Value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out DateTime dtVal))
                {
                    return dtVal;
                }
                return DateTime.MinValue;

            default:
                return element.Value;
        }
    }

    private static object ParseBinaryPlist(byte[] data)
    {
        if (data.Length < 32)
        {
            return null;
        }

        int trailerOffset = data.Length - 32;
        byte offsetIntSize = data[trailerOffset + 6];
        byte objectRefSize = data[trailerOffset + 7];
        long numObjects = ReadBigEndianLong(data, trailerOffset + 8, 8);
        long topObject = ReadBigEndianLong(data, trailerOffset + 16, 8);
        long offsetTableOffset = ReadBigEndianLong(data, trailerOffset + 24, 8);

        long[] offsetTable = new long[numObjects];
        for (long i = 0; i < numObjects; i++)
        {
            int entryPos = (int)(offsetTableOffset + i * offsetIntSize);
            offsetTable[i] = ReadBigEndianLong(data, entryPos, offsetIntSize);
        }

        return ParseBinaryObject(data, (int)topObject, offsetTable, objectRefSize);
    }

    private static object ParseBinaryObject(byte[] data, int objIndex, long[] offsetTable, int objectRefSize)
    {
        if (objIndex < 0 || objIndex >= offsetTable.Length)
        {
            return null;
        }

        int offset = (int)offsetTable[objIndex];
        if (offset < 0 || offset >= data.Length)
        {
            return null;
        }

        byte marker = data[offset];
        int highNibble = (marker & 0xF0) >> 4;
        int lowNibble = marker & 0x0F;

        switch (highNibble)
        {
            case 0x0:
                if (lowNibble == 0x0) return null;
                if (lowNibble == 0x8) return false;
                if (lowNibble == 0x9) return true;
                return null;

            case 0x1:
                int intBytes = 1 << lowNibble;
                return ReadBigEndianLong(data, offset + 1, intBytes);

            case 0x2:
                int realBytes = 1 << lowNibble;
                if (realBytes == 4)
                {
                    byte[] r4 = new byte[4];
                    Array.Copy(data, offset + 1, r4, 0, 4);
                    if (BitConverter.IsLittleEndian) Array.Reverse(r4);
                    return (double)BitConverter.ToSingle(r4, 0);
                }
                if (realBytes == 8)
                {
                    byte[] r8 = new byte[8];
                    Array.Copy(data, offset + 1, r8, 0, 8);
                    if (BitConverter.IsLittleEndian) Array.Reverse(r8);
                    return BitConverter.ToDouble(r8, 0);
                }
                return 0.0;

            case 0x3:
                if (lowNibble == 3)
                {
                    byte[] d8 = new byte[8];
                    Array.Copy(data, offset + 1, d8, 0, 8);
                    if (BitConverter.IsLittleEndian) Array.Reverse(d8);
                    double secs = BitConverter.ToDouble(d8, 0);
                    return new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(secs);
                }
                return DateTime.MinValue;

            case 0x4:
                (int dataLen, int dataHeaderLen) = ReadBinaryCount(data, offset, lowNibble);
                byte[] raw = new byte[dataLen];
                Array.Copy(data, offset + dataHeaderLen, raw, 0, dataLen);
                return raw;

            case 0x5:
                (int strLen, int strHeaderLen) = ReadBinaryCount(data, offset, lowNibble);
                return Encoding.ASCII.GetString(data, offset + strHeaderLen, strLen);

            case 0x6:
                (int uniLen, int uniHeaderLen) = ReadBinaryCount(data, offset, lowNibble);
                return Encoding.BigEndianUnicode.GetString(data, offset + uniHeaderLen, uniLen * 2);

            case 0xA:
                (int arrLen, int arrHeaderLen) = ReadBinaryCount(data, offset, lowNibble);
                List<object> list = new List<object>(arrLen);
                int arrPos = offset + arrHeaderLen;
                for (int i = 0; i < arrLen; i++)
                {
                    int refIndex = (int)ReadBigEndianLong(data, arrPos + i * objectRefSize, objectRefSize);
                    list.Add(ParseBinaryObject(data, refIndex, offsetTable, objectRefSize));
                }
                return list;

            case 0xD:
                (int dictLen, int dictHeaderLen) = ReadBinaryCount(data, offset, lowNibble);
                Dictionary<string, object> dict = new Dictionary<string, object>(dictLen, StringComparer.Ordinal);
                int keysPos = offset + dictHeaderLen;
                int valuesPos = keysPos + dictLen * objectRefSize;
                for (int i = 0; i < dictLen; i++)
                {
                    int keyRef = (int)ReadBigEndianLong(data, keysPos + i * objectRefSize, objectRefSize);
                    int valRef = (int)ReadBigEndianLong(data, valuesPos + i * objectRefSize, objectRefSize);
                    object keyObj = ParseBinaryObject(data, keyRef, offsetTable, objectRefSize);
                    object valObj = ParseBinaryObject(data, valRef, offsetTable, objectRefSize);
                    if (keyObj != null)
                    {
                        dict[keyObj.ToString()] = valObj;
                    }
                }
                return dict;

            default:
                return null;
        }
    }

    private static (int count, int headerLen) ReadBinaryCount(byte[] data, int offset, int lowNibble)
    {
        if (lowNibble != 0x0F)
        {
            return (lowNibble, 1);
        }

        byte nextMarker = data[offset + 1];
        int intBytes = 1 << (nextMarker & 0x0F);
        long count = ReadBigEndianLong(data, offset + 2, intBytes);
        return ((int)count, 2 + intBytes);
    }

    private static long ReadBigEndianLong(byte[] data, int offset, int length)
    {
        long val = 0;
        for (int i = 0; i < length; i++)
        {
            if (offset + i < data.Length)
            {
                val = (val << 8) | data[offset + i];
            }
        }
        return val;
    }
}
