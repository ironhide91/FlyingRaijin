namespace Raijin.Bencode.BObject;

public sealed class BList : BObject<IReadOnlyList<IBObject>>
{
    public BList(IBObject parent, List<IBObject> value) : base(parent, value)
    {

    }
}
