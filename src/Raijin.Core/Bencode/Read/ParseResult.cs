using Raijin.Bencode.BObject;

namespace Raijin.Bencode.Read;

public class ParseResult
{
    public ParseResult(ErrorType error, IBObject bObject, int infoBeginIndex, int infoEndIndex)
    {
                 Error = error;
               BObject = bObject;
        InfoBeginIndex = infoBeginIndex;
          InfoEndIndex = infoEndIndex;
    }

    public readonly ErrorType Error;

    public readonly IBObject BObject;

    public readonly int InfoBeginIndex;

    public readonly int InfoEndIndex;
}