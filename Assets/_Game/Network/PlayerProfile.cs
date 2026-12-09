using UnityEngine;

namespace Walogamejam.Network
{
    /// <summary>Local player profile. Nickname is stored in PlayerPrefs so it is filled on the next launch.</summary>
    public static class PlayerProfile
    {
        public const int MaxNicknameLength = 16;
        const string NicknameKey = "Walogamejam.Nickname";

        public static string Nickname
        {
            get => PlayerPrefs.GetString(NicknameKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(NicknameKey, Sanitize(value));
                PlayerPrefs.Save();
            }
        }

        public static string Sanitize(string nickname)
        {
            nickname = (nickname ?? string.Empty).Trim();
            return nickname.Length > MaxNicknameLength ? nickname.Substring(0, MaxNicknameLength) : nickname;
        }
    }
}
