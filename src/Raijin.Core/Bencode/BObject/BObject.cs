namespace Raijin.Bencode.BObject;

public class BObject<T> : IBObject<T>
{
    protected BObject(IBObject parent, T value)
    {
        this.parent = parent;
        this.value = value;
    }

    private readonly IBObject parent;
    private readonly T value;

    public IBObject Parent { get { return parent; } }

    public T Value { get { return value; } }
}