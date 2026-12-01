using Raijin.Bencode.BObject;
using System.Runtime.CompilerServices;

namespace Raijin.Bencode.Read;

internal static partial class Parser
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ErrorType ParseDictionary(ref IBObject parent, IBObject key)
    {
        var val = new Dictionary<BString, IBObject>();

        var bdict = new BMutableDictionary(parent, val);

        if (parent is BMutableDictionary bMutableDictionary)
        {
            if (key is BString bString)
            {
                bMutableDictionary.Value.Add(bString, bdict);
                parent = bdict;
                return ErrorType.None;
            }

            return ErrorType.KeyShouldBeString;
        }

        if (parent is BMutableList bMutableList)
        {
            bMutableList.Value.Add(bdict);
            parent = bdict;
            return ErrorType.None;
        }

        return ErrorType.Unknown;
    }
}