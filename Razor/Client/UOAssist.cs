using System;

namespace Assistant
{
    /// <summary>
    /// UO Assist IPC is a Windows-only feature. The helper stays as a no-op
    /// shim so existing call sites keep compiling on macOS.
    /// </summary>
    public sealed class UOAssist
    {
        public enum UOAMessage
        {
            First = REGISTER,
            REGISTER = Client.WM_USER + 200,
            COUNT_RESOURCES,
            GET_COORDS,
            GET_SKILL,
            GET_STAT,
            SET_MACRO,
            PLAY_MACRO,
            DISPLAY_TEXT,
            REQUEST_MULTIS,
            ADD_CMD,
            GET_UID,
            GET_SHARDNAME,
            ADD_USER_2_PARTY,
            GET_UO_HWND,
            GET_POISON,
            SET_SKILL_LOCK,
            GET_ACCT_ID,
            RES_COUNT_DONE = Client.WM_USER + 301,
            CAST_SPELL,
            LOGIN,
            MAGERY_LEVEL,
            INT_STATUS,
            SKILL_LEVEL,
            MACRO_DONE,
            LOGOUT,
            STR_STATUS,
            DEX_STATUS,
            ADD_MULTI,
            REM_MULTI,
            MAP_INFO,
            POWERHOUR,
            Last = POWERHOUR
        }

        internal static int LevenshteinDistance(string string1, string string2)
        {
            if (string.IsNullOrEmpty(string1))
            {
                if (string.IsNullOrEmpty(string2))
                    return 0;
                return string2.Length;
            }

            if (string.IsNullOrEmpty(string2))
                return string1.Length;

            int str1Len = string1.Length;
            int str2Len = string2.Length;

            if (str1Len >= 2 && str2Len >= 2)
            {
                bool areFirstTwoCharactersEqual =
                    string.Equals(string1.Substring(0, 2), string2.Substring(0, 2), StringComparison.OrdinalIgnoreCase);
                if (!areFirstTwoCharactersEqual)
                    return 1000;
            }

            int[,] d = new int[str1Len + 1, str2Len + 1];
            for (int i = 0; i <= str1Len; i++)
                d[i, 0] = i;
            for (int j = 0; j <= str2Len; j++)
                d[0, j] = j;

            for (int i = 1; i <= str1Len; i++)
            {
                for (int j = 1; j <= str2Len; j++)
                {
                    int cost = char.ToLowerInvariant(string1[i - 1]) == char.ToLowerInvariant(string2[j - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                }
            }
            return d[str1Len, str2Len];
        }

        public static int NotificationCount => 0;

        public static int OnUOAMessage(MainForm razor, int Msg, int wParam, int lParam) => 0;

        public static void PostCounterUpdate(int counter, int count) { }
        public static void PostSpellCast(int spell) { }
        public static void PostLogin(int serial) { }
        public static void PostLogout() { }
        public static void PostMapChange(int map) { }
        public static void PostSkillUpdate(int skill, int val) { }
        public static void PostRemoveMulti(Item item) { }
        public static void PostAddMulti(TypeID iid, Point3D position) { }
        public static void PostHitsUpdate() { }
        public static void PostManaUpdate() { }
        public static void PostStamUpdate() { }
        public static void PostMacroStop() { }
        public static void PostTextSend(string text) { }
    }
}
