using UnityEngine;

namespace Project.Settings
{
    public static class AdsConsent
    {
        const string ChosenKey = "AdsConsentChosen";
        const string GrantedKey = "AdsConsentGranted";

        public static bool HasChoice => PlayerPrefs.GetInt(ChosenKey, 0) == 1;

        public static bool Granted => PlayerPrefs.GetInt(GrantedKey, 0) == 1;

        public static void Set(bool granted)
        {
            PlayerPrefs.SetInt(ChosenKey, 1);
            PlayerPrefs.SetInt(GrantedKey, granted ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
