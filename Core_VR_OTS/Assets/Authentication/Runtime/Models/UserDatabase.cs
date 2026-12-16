using System;
using System.Collections.Generic;

namespace VRCore.Authentication
{
    /// <summary>Root object serialised to users.json.</summary>
    [Serializable]
    public sealed class UserDatabase
    {
        public int version = 1;
        public List<UserData> users = new List<UserData>();
    }
}
