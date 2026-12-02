using UnityEngine;

namespace CompanyCore.UI
{
    [System.Serializable]
    public class UIScreenId
    {
        [SerializeField]
        private string id;

        public string Id => id;

        public UIScreenId(string id)
        {
            this.id = id;
        }

        public override bool Equals(object obj)
        {
            if (obj is UIScreenId other)
                return id == other.id;

            if (obj is string str)
                return id == str;

            return false;
        }

        public override int GetHashCode()
            => id?.GetHashCode() ?? 0;

        public override string ToString()
            => id;

        public static implicit operator string(UIScreenId screenId)
            => screenId?.Id;

        public static implicit operator UIScreenId(string id)
            => new(id);
    }
}
