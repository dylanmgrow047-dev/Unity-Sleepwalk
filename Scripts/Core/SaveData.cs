using System;
using UnityEngine;

namespace Sleepwalk.Core
{
    /// <summary>
    /// The progress that is kept between play sessions. Stored with PlayerPrefs as JSON.
    /// (Later this grows to hold charms, unlocks, and so on.)
    /// </summary>
    [Serializable]
    public class SaveData
    {
        const string Key = "sleepwalk.save.v1";

        public int runsAttempted;
        public int dreamsEscaped;
        /// <summary>-1 means "no time yet".</summary>
        public int bestTimeSeconds = -1;

        // ---- added in Step 2 (apartment) ----
        /// <summary>Which of the 3 TV channels is showing (the original cycles 0-3; 3 repeats channel 0).</summary>
        public int tvChannel;
        /// <summary>Dream Eggs banked to spend in the meadow shop later.</summary>
        public int eggCurrency;
        public bool foundApartmentEgg;
        /// <summary>The apartment slowly changes as you progress (paintings turn red at 2+).</summary>
        public int apartmentStage;

        public bool IsReturningPlayer => runsAttempted > 0;

        public string BestTimeLabel
        {
            get
            {
                if (bestTimeSeconds < 0) return "--:--";
                return (bestTimeSeconds / 60) + ":" + (bestTimeSeconds % 60).ToString("00");
            }
        }

        public static SaveData Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new SaveData();
            try { return JsonUtility.FromJson<SaveData>(json) ?? new SaveData(); }
            catch (Exception) { return new SaveData(); }
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
