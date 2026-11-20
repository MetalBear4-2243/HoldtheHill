using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HoldTheHill.Features.Home;
using UnityEngine;

namespace HoldTheHill.EditorTools
{
    /// <summary>
    /// Reads the nest art's <c>rooms.json</c> (nested arrays, which JsonUtility cannot read) into plain
    /// dictionaries, lists, doubles, strings and bools, and turns its pixel coordinates into world positions.
    /// Editor only: the builders read it, the game never does.
    /// </summary>
    internal static class NestRoomsJson
    {
        /// <summary>The art's pixels per unit; the pictures are 640x360, so the nest is 20 x 11.25 units.</summary>
        public const int PixelsPerUnit = NestCamera.PixelsPerUnit;
        public const int PictureWidth = 640;
        public const int PictureHeight = 360;

        /// <summary>
        /// A rooms.json pixel (origin top-left, y down) as a world point, with the picture centred on the origin.
        /// Whole pixels stay whole: the picture's centre (320, 180) is itself a whole pixel.
        /// </summary>
        public static Vector2 ToWorld(double x, double y)
        {
            return new Vector2((float)((x - PictureWidth / 2) / PixelsPerUnit), (float)((PictureHeight / 2 - y) / PixelsPerUnit));
        }

        public static Dictionary<string, object> Object(object value, string what)
        {
            return value as Dictionary<string, object> ?? throw new FormatException($"rooms.json: {what} is not an object.");
        }

        public static List<object> Array(object value, string what)
        {
            return value as List<object> ?? throw new FormatException($"rooms.json: {what} is not a list.");
        }

        public static object Get(Dictionary<string, object> parent, string key, string what)
        {
            if (!parent.TryGetValue(key, out object value))
            {
                throw new FormatException($"rooms.json: {what} has no '{key}'.");
            }
            return value;
        }

        /// <summary>A [x, y] pair as a world point.</summary>
        public static Vector2 Point(object value, string what)
        {
            List<object> pair = Array(value, what);
            if (pair.Count != 2)
            {
                throw new FormatException($"rooms.json: {what} is not an [x, y] pair.");
            }
            return ToWorld(Number(pair[0], what), Number(pair[1], what));
        }

        /// <summary>A polygon [[x, y], ...] as world points.</summary>
        public static Vector2[] Polygon(object value, string what)
        {
            List<object> list = Array(value, what);
            var points = new Vector2[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                points[i] = Point(list[i], what);
            }
            return points;
        }

        public static double Number(object value, string what)
        {
            if (value is double number)
            {
                return number;
            }
            throw new FormatException($"rooms.json: {what} holds a value that is not a number.");
        }

        // ---- parser ------------------------------------------------------------------------

        public static object Parse(string text)
        {
            int at = 0;
            object value = ReadValue(text, ref at);
            SkipSpace(text, ref at);
            if (at != text.Length)
            {
                throw new FormatException($"rooms.json: unexpected text at character {at}.");
            }
            return value;
        }

        private static object ReadValue(string s, ref int i)
        {
            SkipSpace(s, ref i);
            if (i >= s.Length)
            {
                throw new FormatException("rooms.json: ends early.");
            }

            char c = s[i];
            switch (c)
            {
                case '{': return ReadObject(s, ref i);
                case '[': return ReadArray(s, ref i);
                case '"': return ReadString(s, ref i);
                case 't': Expect(s, ref i, "true"); return true;
                case 'f': Expect(s, ref i, "false"); return false;
                case 'n': Expect(s, ref i, "null"); return null;
                default: return ReadNumber(s, ref i);
            }
        }

        private static Dictionary<string, object> ReadObject(string s, ref int i)
        {
            var result = new Dictionary<string, object>();
            i++; // {
            SkipSpace(s, ref i);
            if (s[i] == '}')
            {
                i++;
                return result;
            }

            while (true)
            {
                SkipSpace(s, ref i);
                string key = ReadString(s, ref i);
                SkipSpace(s, ref i);
                Expect(s, ref i, ":");
                result[key] = ReadValue(s, ref i);
                SkipSpace(s, ref i);
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }
                Expect(s, ref i, "}");
                return result;
            }
        }

        private static List<object> ReadArray(string s, ref int i)
        {
            var result = new List<object>();
            i++; // [
            SkipSpace(s, ref i);
            if (s[i] == ']')
            {
                i++;
                return result;
            }

            while (true)
            {
                result.Add(ReadValue(s, ref i));
                SkipSpace(s, ref i);
                if (s[i] == ',')
                {
                    i++;
                    continue;
                }
                Expect(s, ref i, "]");
                return result;
            }
        }

        private static string ReadString(string s, ref int i)
        {
            Expect(s, ref i, "\"");
            var text = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\')
                {
                    text.Append(c);
                    continue;
                }

                char e = s[i++];
                switch (e)
                {
                    case 'n': text.Append('\n'); break;
                    case 't': text.Append('\t'); break;
                    case 'r': text.Append('\r'); break;
                    case 'b': text.Append('\b'); break;
                    case 'f': text.Append('\f'); break;
                    case 'u':
                        text.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: text.Append(e); break; // \" \\ \/
                }
            }
            i++; // closing quote
            return text.ToString();
        }

        private static double ReadNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
            {
                i++;
            }
            if (i == start)
            {
                throw new FormatException($"rooms.json: unexpected '{s[i]}' at character {i}.");
            }
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static void Expect(string s, ref int i, string word)
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) != 0)
            {
                throw new FormatException($"rooms.json: expected '{word}' at character {i}.");
            }
            i += word.Length;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i]))
            {
                i++;
            }
        }
    }
}
