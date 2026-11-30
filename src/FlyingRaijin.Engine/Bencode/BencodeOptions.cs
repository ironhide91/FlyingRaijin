namespace FlyingRaijin.Bencode
{
    public sealed class BencodeOptions
    {
        public int MaxDepth { get; set; } = 128;
        public int MaxStringLength { get; set; } = 64 * 1024 * 1024;
        public int MaxCollectionLength { get; set; } = 1000000;
        public bool RejectDuplicateKeys { get; set; } = true;
    }
}