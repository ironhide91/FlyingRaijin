namespace Raijin.Bencode.BObject;

public sealed class NullBObject : IBObject
{
    public static readonly NullBObject Instance = new NullBObject();

    private NullBObject()
    {

    }

    public IBObject Parent { get { return this; } }
}