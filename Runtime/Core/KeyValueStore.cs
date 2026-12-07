using System.Collections.Generic;
using UnityEngine;

namespace NotificationsKit
{
    /// <summary>Where the kit saves the player's choices. PlayerPrefs in the game, memory in tests.</summary>
    internal interface IKeyValueStore
    {
        int    GetInt(string key, int defaultValue);
        void   SetInt(string key, int value);
        string GetString(string key, string defaultValue);
        void   SetString(string key, string value);
        void   Save();
    }

    internal sealed class PlayerPrefsStore : IKeyValueStore
    {
        public int    GetInt(string key, int defaultValue)       => PlayerPrefs.GetInt(key, defaultValue);
        public void   SetInt(string key, int value)              => PlayerPrefs.SetInt(key, value);
        public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(key, defaultValue);
        public void   SetString(string key, string value)        => PlayerPrefs.SetString(key, value);
        public void   Save()                                     => PlayerPrefs.Save();
    }

    internal sealed class MemoryStore : IKeyValueStore
    {
        private readonly Dictionary<string, object> _values = new Dictionary<string, object>();

        public int    GetInt(string key, int defaultValue)       => _values.TryGetValue(key, out var v) && v is int i ? i : defaultValue;
        public void   SetInt(string key, int value)              => _values[key] = value;
        public string GetString(string key, string defaultValue) => _values.TryGetValue(key, out var v) && v is string s ? s : defaultValue;
        public void   SetString(string key, string value)        => _values[key] = value;
        public void   Save() { }
    }
}
