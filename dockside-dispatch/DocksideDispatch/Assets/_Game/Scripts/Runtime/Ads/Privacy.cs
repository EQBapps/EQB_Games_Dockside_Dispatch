using System.Collections.Generic;
using System.Globalization;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace Dockside
{
    /// <summary>
    /// Player privacy choices for ads, saved in PlayerPrefs and passed to LevelPlay before it initializes.
    ///  - GDPR on Android: Google's certified consent message (Consent, UMP), which decides from the player's location
    ///    and hands the answer to LevelPlay itself. Nothing here is passed on for it.
    ///  - GDPR elsewhere (iOS, which has no AdMob yet, and the Editor): our own question, asked once on first launch when
    ///    the phone's region or its time zone is in the EU/EEA, the UK or Switzerland. LevelPlay waits for the answer.
    ///  - CCPA/CPRA: a "Do not sell or share my info" opt-out, off by default, changeable under Pause > Privacy.
    /// This is a technical implementation, not legal advice.
    /// </summary>
    public static class Privacy
    {
        private const string GdprKey = "dd.privacy.gdpr", CcpaKey = "dd.privacy.ccpa_optout";

        /// <summary>The privacy policy (the same page the Play listing links to), opened from Pause > Privacy and the consent card.</summary>
        public const string PolicyUrl = "https://eqbsolutions.com/game/privacy-policy";

        private static readonly HashSet<string> GdprRegions = new HashSet<string>
        {
            // EU member states
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU", "IE", "IT", "LV", "LT",
            "LU", "MT", "NL", "PL", "PT", "RO", "SK", "SI", "ES", "SE",
            // Rest of the EEA, plus the UK and Switzerland
            "IS", "LI", "NO", "GB", "CH",
        };

        public static string Region
        {
            get
            {
                try { return RegionInfo.CurrentRegion.TwoLetterISORegionName.ToUpperInvariant(); }
                catch { return ""; }
            }
        }

        /// <summary>
        /// Our own question's test (UMP decides by location on Android): the phone's region is in the list, or its time
        /// zone is a European one, which also catches players in Europe whose phone is set to another region's format.
        /// </summary>
        public static bool GdprApplies => GdprRegions.Contains(Region) || EuropeanTimeZone;

        private static bool EuropeanTimeZone
        {
            get
            {
                try
                {
                    string id = System.TimeZoneInfo.Local.Id ?? "";
                    return id.StartsWith("Europe/") || id == "Atlantic/Canary" || id == "Atlantic/Madeira" || id == "Atlantic/Azores"
                        || id == "Atlantic/Reykjavik" || id == "Arctic/Longyearbyen";
                }
                catch { return false; }
            }
        }

        /// <summary>-1 = not asked yet, 0 = declined, 1 = consented.</summary>
        public static int GdprAnswer
        {
            get => PlayerPrefs.GetInt(GdprKey, -1);
            set { PlayerPrefs.SetInt(GdprKey, value); PlayerPrefs.Save(); }
        }

        public static bool CcpaOptOut
        {
            get => PlayerPrefs.GetInt(CcpaKey, 0) == 1;
            set { PlayerPrefs.SetInt(CcpaKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>True when the first-launch consent question still has to be shown.</summary>
        public static bool NeedsGdprAnswer => !Consent.UsesUmp && Monetization.AdsAllowed && GdprApplies && GdprAnswer < 0;

        /// <summary>Pause > Privacy shows our own "Personalised ads" switch (only where UMP isn't used).</summary>
        public static bool ShowsGdprToggle => !Consent.UsesUmp && (GdprApplies || GdprAnswer >= 0);

        /// <summary>Ads may initialize once no required question is outstanding.</summary>
        public static bool Ready => !NeedsGdprAnswer;

        /// <summary>Passes the saved choices to LevelPlay. Call before LevelPlay.Init(), and again whenever they change.</summary>
        public static void ApplyToLevelPlay()
        {
            // With UMP, LevelPlay reads the certified consent itself; a value set here would override it.
            if (!Consent.UsesUmp && (GdprApplies || GdprAnswer >= 0)) LevelPlayPrivacySettings.SetGDPRConsent(GdprAnswer == 1);
            LevelPlayPrivacySettings.SetCCPA(CcpaOptOut);
        }
    }
}
