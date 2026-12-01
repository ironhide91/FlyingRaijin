namespace Raijin.Bencode.BObject;

public interface IBObject<T> : IBObject
{
    T Value { get; }
}