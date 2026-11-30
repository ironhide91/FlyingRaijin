using Raijin.Bencode.BObject;

namespace Raijin.Bencode.Read;

public class ParseResult<T> : ParseResult where T : IBObject
{
    public ParseResult(ErrorType error, T bObject, int infoBeginIndex, int infoEndIndex)
        : base(error, bObject, infoBeginIndex, infoEndIndex)
    {
        Error = error;
        BObject = bObject;
    }

    public readonly new ErrorType Error;

    public readonly new T BObject;
}