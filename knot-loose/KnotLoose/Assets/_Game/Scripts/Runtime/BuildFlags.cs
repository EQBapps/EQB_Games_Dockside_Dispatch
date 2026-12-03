using UnityEngine;

namespace KnotLoose
{
    /// <summary>
    /// Build-time switches. Test tools (Go to level, Skip level, Sky preview) are compiled in only for the editor and
    /// for builds made with KnotLoose > Build Android APK (test tools), which add the KNOTLOOSE_TEST_TOOLS define.
    /// Store builds never contain them.
    /// No-ads test builds (KnotLoose > Build Android APK (test tools, no ads)) add KNOTLOOSE_NO_ADS: the game then runs
    /// as it does on a TV (see Monetization): the ad SDK never starts, no privacy or consent questions, and boosters
    /// and second chances cost coins. For testing play without ads; store builds never set it.
    /// </summary>
    public static class BuildFlags
    {
#if KNOTLOOSE_TEST_TOOLS
        private const bool TestToolsDefine = true;
#else
        private const bool TestToolsDefine = false;
#endif
        public static bool TestTools => Application.isEditor || TestToolsDefine;

#if KNOTLOOSE_NO_ADS
        public const bool NoAds = true;
#else
        public const bool NoAds = false;
#endif
    }
}
