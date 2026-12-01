using System.Collections.Generic;

namespace Raijin.Bencode.BObject
{
    public sealed class BDictionary : BObject<IReadOnlyDictionary<BString, IBObject>>
    {
        private readonly Dictionary<string, IBObject> dict = new Dictionary<string, IBObject>();

        public BDictionary(IBObject parent, IReadOnlyDictionary<BString, IBObject> value) : base(parent, value)
        {

        }

        public bool ContainsKey(string key)
        {
            if (dict == null || dict.Count == 0)
                return false;

            return dict.ContainsKey(key);
        }

        public IBObject this[string key]
        {
            get
            {
                if (dict.ContainsKey(key))
                    return dict[key];

                return null!;
            }
        }

        public void SyncInternalStringDictionary()
        {
            dict.Clear();

            foreach (var item in Value)
                dict.Add(item.Key.ToString(), item.Value);
        }        
    }
}