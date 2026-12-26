using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Runs without scenes or PlayerPrefs. Use fixed prices so balance tuning cannot affect the checks.
public static class PlayerProgressChecks
{
    [MenuItem("Paw Path/Check Player Progress")]
    public static void Run()
    {
        var economy = ScriptableObject.CreateInstance<EconomyConfig>();
        try
        {
            economy.winReward = 40;
            economy.loseReward = 10;
            economy.upgradeBasePrice = 100;
            economy.upgradeGrowthMultiplier = 1.5f;
            economy.rewardBonusPerLevel = 10;
            var save = new MemorySave();
            var progress = new PlayerProgress(save, economy);

            Check(!progress.TryUpgrade() && progress.Coins == 0, "Insufficient funds");
            save.SetInt("coins", 100);
            Check(progress.TryUpgrade() && progress.Coins == 0 && save.GetInt("reward_upgrade_level") == 1,
                "Exact-price purchase");
            Check(progress.Price == 150 && progress.BaseWin(1) == 50, "Shop preview");

            var payout = progress.Complete(1, 5, 3, 1);
            Check(payout.Total == 70 && save.GetInt("coins") == 70, "Three stars and a bank shot");
            Check(save.GetInt("unlocked_level") == 2, "Next level");
            progress.Complete(5, 5, 1, 0);
            Check(save.GetInt("unlocked_level") == 5, "Final level cap");
            progress.Complete(1, 5, 1, 0);
            Check(save.GetInt("best_stars_1") == 3 && save.GetInt("unlocked_level") == 5,
                "Replay keeps best score and unlocks");
            Check(progress.Lose().Total == 10 && progress.Coins == 190, "Loss payout");
            Debug.Log("Paw Path player progress checks passed.");
        }
        finally
        {
            Object.DestroyImmediate(economy);
        }
    }

    private static void Check(bool passed, string scenario)
    {
        if (!passed) throw new System.InvalidOperationException("Progress check failed - " + scenario);
    }

    private sealed class MemorySave : ISaveService
    {
        private readonly Dictionary<string, int> _values = new();
        public int GetInt(string key, int fallback = 0) => _values.TryGetValue(key, out int value) ? value : fallback;
        public void SetInt(string key, int value) => _values[key] = value;
        public void SetInts(string firstKey, int firstValue, string secondKey, int secondValue)
        {
            SetInt(firstKey, firstValue);
            SetInt(secondKey, secondValue);
        }
        public void SaveNow() { }
    }
}
