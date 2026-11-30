namespace Raijin.Bencode.Read;

public enum ErrorType
{
    None,
    Unknown,
    // integer
    IntegerInvalid,
    IntegerOutOfInt64Range,
    // string
    StringLessCharsThanSpecified,
    StringInvalidStringLength,
    StringInvalid,
    KeyShouldBeString,
    // list
    ListInvalid,
    // dictionary
    DictionaryInvalid
}