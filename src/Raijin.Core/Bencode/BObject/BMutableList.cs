namespace Raijin.Bencode.BObject;

public sealed class BMutableList : BObject<IList<IBObject>>
{
    public BMutableList(IBObject parent, IList<IBObject> value) : base(parent, value)
    {

    }
}