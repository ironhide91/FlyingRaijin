using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Text;
namespace FlyingRaijin.Bencode
{
    public static class BencodeReader
    {
        public static BencodeDocument Parse(ReadOnlyMemory<byte> data, BencodeOptions options = null)
        {
            if (data.Length == 0) { throw new BencodeParseException("Input is empty", 0); }
            options ??= new BencodeOptions();
            if (options.MaxDepth < 1 || options.MaxStringLength < 0 || options.MaxCollectionLength < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "Parser limits must be non-negative and max depth must be at least one.");
            }
            byte[] buffer = data.ToArray();
            Parser parser = new Parser(buffer, options);
            BValue root = parser.ParseValue(0);
            if (parser.Position != buffer.Length) { throw new BencodeParseException("Trailing data after the root value", parser.Position); }
            return new BencodeDocument(buffer, root, parser.InfoOffset, parser.InfoLength);
        }
        public static bool TryParse(ReadOnlyMemory<byte> data, out BencodeDocument document, out BencodeParseException error, BencodeOptions options = null)
        {
            try { document = Parse(data, options); error = null; return true; }
            catch (BencodeParseException exception) { document = null; error = exception; return false; }
        }
        private sealed class Parser
        {
            private readonly byte[] _data;
            private readonly BencodeOptions _options;
            public Parser(byte[] data, BencodeOptions options) { _data = data; _options = options; }
            public int Position { get; private set; }
            public int InfoOffset { get; private set; } = -1;
            public int InfoLength { get; private set; }
            public BValue ParseValue(int depth)
            {
                if (depth > _options.MaxDepth) { throw Error("Maximum nesting depth exceeded"); }
                if (Position >= _data.Length) { throw Error("Unexpected end of input"); }
                byte token = _data[Position];
                if (token == (byte)'i') { return ParseInteger(); }
                if (token == (byte)'l') { return ParseList(depth); }
                if (token == (byte)'d') { return ParseDictionary(depth); }
                if (token >= (byte)'0' && token <= (byte)'9') { return ParseString(); }
                throw Error("Unexpected token");
            }
            private BInteger ParseInteger()
            {
                Position++;
                int start = Position;
                while (Position < _data.Length && _data[Position] != (byte)'e') { Position++; }
                if (Position >= _data.Length || Position == start) { throw Error("Invalid integer"); }
                int length = Position - start;
                bool negative = _data[start] == (byte)'-';
                int digitStart = negative ? start + 1 : start;
                if (digitStart == Position || (Position - digitStart > 1 && _data[digitStart] == (byte)'0') ||
                    (negative && Position - digitStart == 1 && _data[digitStart] == (byte)'0'))
                {
                    throw new BencodeParseException("Non-canonical integer", start);
                }
                for (int i = digitStart; i < Position; i++)
                {
                    if (_data[i] < (byte)'0' || _data[i] > (byte)'9') { throw new BencodeParseException("Invalid integer digit", i); }
                }
                if (!Utf8Parser.TryParse(_data.AsSpan(start, length), out long value, out int consumed) || consumed != length)
                {
                    throw new BencodeParseException("Integer is outside Int64 range", start);
                }
                Position++;
                return new BInteger(value);
            }
            private BString ParseString()
            {
                int start = Position;
                long length = 0;
                while (Position < _data.Length && _data[Position] != (byte)':')
                {
                    byte digit = _data[Position];
                    if (digit < (byte)'0' || digit > (byte)'9') { throw Error("Invalid string length"); }
                    if (Position == start + 1 && _data[start] == (byte)'0') { throw new BencodeParseException("Non-canonical string length", start); }
                    int numericDigit = digit - (byte)'0';
                    if (length > (long.MaxValue - numericDigit) / 10)
                    {
                        throw new BencodeParseException("String length is outside the supported range", start);
                    }
                    length = (length * 10) + numericDigit;
                    if (length > _options.MaxStringLength || length > int.MaxValue)
                    {
                        throw new BencodeParseException("String length exceeds configured limit", start);
                    }
                    Position++;
                }
                if (Position >= _data.Length || Position == start) { throw Error("Invalid string length"); }
                Position++;
                if (length > _data.Length - Position) { throw Error("String extends beyond end of input"); }
                ReadOnlyMemory<byte> bytes = new ReadOnlyMemory<byte>(_data, Position, (int)length);
                Position += (int)length;
                return new BString(bytes);
            }
            private BList ParseList(int depth)
            {
                Position++;
                List<BValue> items = new List<BValue>();
                while (true)
                {
                    if (Position >= _data.Length) { throw Error("Unterminated list"); }
                    if (_data[Position] == (byte)'e') { Position++; return new BList(items); }
                    if (items.Count >= _options.MaxCollectionLength) { throw Error("List exceeds configured item limit"); }
                    items.Add(ParseValue(depth + 1));
                }
            }
            private BDictionary ParseDictionary(int depth)
            {
                Position++;
                List<KeyValuePair<BString, BValue>> entries = new List<KeyValuePair<BString, BValue>>();
                HashSet<string> seen = _options.RejectDuplicateKeys ? new HashSet<string>(StringComparer.Ordinal) : null;
                while (true)
                {
                    if (Position >= _data.Length) { throw Error("Unterminated dictionary"); }
                    if (_data[Position] == (byte)'e') { Position++; return new BDictionary(entries); }
                    if (entries.Count >= _options.MaxCollectionLength) { throw Error("Dictionary exceeds configured item limit"); }
                    if (_data[Position] < (byte)'0' || _data[Position] > (byte)'9') { throw Error("Dictionary key must be a byte string"); }
                    BString key = ParseString();
                    if (seen != null && !seen.Add(Convert.ToBase64String(key.Bytes.Span)))
                    {
                        throw new BencodeParseException("Duplicate dictionary key", Position);
                    }
                    bool infoKey = key.Bytes.Span.SequenceEqual("info"u8);
                    int valueStart = Position;
                    BValue value = ParseValue(depth + 1);
                    if (depth == 0 && infoKey && value is BDictionary && InfoOffset < 0)
                    {
                        InfoOffset = valueStart;
                        InfoLength = Position - valueStart;
                    }
                    entries.Add(new KeyValuePair<BString, BValue>(key, value));
                }
            }
            private BencodeParseException Error(string message) { return new BencodeParseException(message, Position); }
        }
    }
}