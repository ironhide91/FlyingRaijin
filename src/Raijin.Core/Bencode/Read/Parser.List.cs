using Raijin.Bencode.BObject;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Raijin.Bencode.Read
{
    internal static partial class Parser
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ErrorType ParseList(ref IBObject parent, IBObject key)
        {
            var val = new List<IBObject>();

            var bList = new BMutableList(parent, val);

            if (parent is BMutableDictionary bMutableDictionary)
            {
                if (key is BString bString)
                {
                    bMutableDictionary.Value.Add(bString, bList);
                    parent = bList;
                    return ErrorType.None;
                }

                return ErrorType.KeyShouldBeString;
            }

            if (parent is BList)
            {
                (parent as BList).Value.Add(bList);
                parent = bList;
                return ErrorType.None;
            }

            return ErrorType.Unknown;
        }
    }
}