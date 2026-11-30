using Raijin.Bencode.BObject;
using System.Runtime.CompilerServices;

namespace Raijin.Bencode.Read;

internal static partial class Parser
{
    private static readonly ParseResult ErrorResult =
        new ParseResult(ErrorType.Unknown, NullBObject.Instance, -1, -1);

    private const string InfoKey = "info";
    private const string PeerId = "peer id";

    public static ParseResult<T> Parse<T>(ReadOnlySpan<byte> bytes) where T : IBObject
    {
        var result = Parse(bytes);

        if (result.BObject == null || result.BObject is T)
            return new ParseResult<T>(
                result.Error,
                result.BObject is T tObj ? tObj : default!,
                result.InfoBeginIndex,
                result.InfoEndIndex);

        return new ParseResult<T>(ErrorType.Unknown, default!, -1, -1);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ParseResult Parse(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0)
            return ErrorResult;

        IBObject root;
        ErrorType error = ErrorType.None;

        int index = -1;
        int dictionaryCount = 0;
        int listCount = 0;

        //log.Debug($"MetaInfo length {bytes.Length}");

        // determine root type
        switch (bytes[++index])
        {
            // dictionary
            case dictStart:
                dictionaryCount++;
                var dict = new Dictionary<BString, IBObject>();
                var bdict = new BDictionary(NullBObject.Instance, dict);
                root = bdict;
                break;
            // list
            case listStart:
                listCount++;
                var list = new List<IBObject>();
                var bList = new BList(NullBObject.Instance, list);
                root = bList;
                break;
            // integer
            case intStart:
                error = ParseSingleInteger(bytes, NullBObject.Instance, ref index, out root);
                if (error.HasError())
                    return new ParseResult(error, NullBObject.Instance, -1, -1);
                return new ParseResult(error, root, -1, -1);
            // string
            case byte b when PositiveIntegerBytes.Contains(b):
                error = ParseSingleString(bytes, NullBObject.Instance, isByteEncoded: false, ref index, out root);
                if (error.HasError())
                    return new ParseResult(error, NullBObject.Instance, -1, -1);
                return new ParseResult(error, root, -1, -1);
            // unknown
            default:
                return ErrorResult;
        }

        IBObject currentParent = root;
        IBObject key = NullBObject.Instance;

        bool expectingKey = (dictionaryCount > 0);
        int infoDictionatStartIndex = -1;          
        int infoDictionatEndIndex = -1;
        int infoDictionatCount = -1;
        bool isInfoDictionary = false;

        // process nested types
        while (++index < bytes.Length)
        {
            switch (bytes[index])
            {
                // dictionary
                case dictStart:
                    {
                        dictionaryCount++;

                        if (isInfoDictionary)
                        {
                            infoDictionatCount = dictionaryCount;
                            infoDictionatStartIndex = index;
                        }

                        error = ParseDictionary(ref currentParent, key);

                        if (error.HasError())
                            return new ParseResult(error, NullBObject.Instance, -1, -1);

                        SetExpectingKeyFlag(ref dictionaryCount, ref expectingKey);

                        break;
                    }
                // list
                case listStart:
                    {
                        listCount++;

                        error = ParseList(ref currentParent, key);

                        if (error.HasError())
                            return new ParseResult(error, NullBObject.Instance, -1, -1);

                        SetExpectingKeyFlag(ref dictionaryCount, ref expectingKey);

                        break;
                    }
                // integer
                case intStart:
                {
                    error = ParseInteger(bytes, currentParent, ref index, key);
                    
                    if (error.HasError())
                        return new ParseResult(error, NullBObject.Instance, -1, -1);
                    
                    SetExpectingKeyFlag(ref dictionaryCount, ref expectingKey);
                    
                    break;
                }
                // end - dictionary, list, integer
                case end:
                    {
                        if (currentParent is BDictionary dict)
                        {
                            dict.SyncInternalStringDictionary();

                            if (dictionaryCount == infoDictionatCount)
                            {
                                isInfoDictionary = false;
                                infoDictionatEndIndex = (index);
                            }

                            dictionaryCount--;

                            if (currentParent.Parent != null)
                                currentParent = currentParent.Parent;

                            break;
                        }

                        if (currentParent is BList)
                        {
                            listCount--;

                            if (currentParent.Parent != null)
                                currentParent = currentParent.Parent;

                            break;
                        }

                        break;
                    }
                // string
                case byte b when PositiveIntegerBytes.Contains(b):
                    {
                        error = ParseString(bytes, currentParent, ref index, ref expectingKey, ref key);

                        if (error.HasError())
                            return new ParseResult(error, NullBObject.Instance, -1, -1);

                        if (key is BString @keyString && keyString.StringValue == InfoKey)
                            isInfoDictionary = true;

                        break;
                    }
                // unkown
                default:
                    return new ParseResult(ErrorType.Unknown, NullBObject.Instance, -1, -1);
            }
        }

        if (dictionaryCount != 0)
            return new ParseResult(ErrorType.DictionaryInvalid, NullBObject.Instance, -1, -1);

        if (listCount != 0)
            return new ParseResult(ErrorType.ListInvalid, NullBObject.Instance, -1, -1);            

        return new ParseResult(error, currentParent, infoDictionatStartIndex, infoDictionatEndIndex);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetExpectingKeyFlag(ref int dictionaryCount, ref bool expectingKey)
    {
        if (dictionaryCount > 0)
            expectingKey = true;
    }
}