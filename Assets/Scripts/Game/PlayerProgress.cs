using UnityEngine;

// One place for save keys, purchases and level rewards. No scene objects required.
public sealed class PlayerProgress
{
    public const string CoinsKey = "coins";
    public const int RewardedAdCoins = 50;
    public const string UpgradeKey = "reward_upgrade_level";
    public const string MovesKey = "move_upgrade_level";
    public const string UnlockedKey = "unlocked_level";
    public static string BestKey(int level) => "best_stars_" + level;

    private readonly ISaveService _save;
    private readonly EconomyConfig _economy;

    public PlayerProgress(ISaveService save, EconomyConfig economy)
    {
        _save = save;
        _economy = economy;
    }

    public int Coins => _save.GetInt(CoinsKey);
    public int Upgrade => _save.GetInt(UpgradeKey);
    public int Price => _economy.GetUpgradePrice(Upgrade);
    private int UpgradeBonus(int tier) => tier * _economy.rewardBonusPerLevel;
    public int BaseWin(int tier) => _economy.winReward + UpgradeBonus(tier);

    public int MoveTier => _save.GetInt(MovesKey);
    public int MovePrice => _economy.GetMovePrice(MoveTier);
    public int ExtraMoves(int tier) => tier * _economy.movesPerUpgrade;

    public bool TryUpgrade() => TryBuy(UpgradeKey, Price);
    public bool TryUpgradeMoves() => TryBuy(MovesKey, MovePrice);

    // A price of zero means the upgrade is at its maximum.
    private bool TryBuy(string key, int price)
    {
        int balance = Coins;
        if (price <= 0 || balance < price) return false;
        _save.SetInts(CoinsKey, balance - price, key, _save.GetInt(key) + 1);
        return true;
    }

    public LevelPayout Complete(int level, int levelCount, int stars, int bankShots)
    {
        var payout = new LevelPayout(_economy.winReward, UpgradeBonus(Upgrade), stars, bankShots);
        string key = BestKey(level);
        if (_save.GetInt(key, -1) < stars) _save.SetInt(key, stars);
        int unlocked = Mathf.Min(levelCount, Mathf.Max(_save.GetInt(UnlockedKey, 1), level + 1));
        _save.SetInts(CoinsKey, Coins + payout.Total, UnlockedKey, unlocked);
        return payout;
    }

    public LevelPayout Lose()
    {
        var payout = new LevelPayout(_economy.loseReward, 0, 0, 0);
        _save.SetInt(CoinsKey, Coins + payout.Total);
        return payout;
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0) return;
        _save.SetInt(CoinsKey, Coins + amount);
    }
}

// Snapshot the amounts at the finish line so the UI displays exactly what was saved.
public readonly struct LevelPayout
{
    public const int StarBonus = 5;
    public readonly int Base, Upgrade, Stars, BankShots;
    public int StarPay => Stars * StarBonus;
    public int BankPay => BankShots * StarBonus;
    public int Total => Base + Upgrade + StarPay + BankPay;

    public LevelPayout(int baseReward, int upgrade, int stars, int bankShots)
    {
        Base = baseReward;
        Upgrade = upgrade;
        Stars = stars;
        BankShots = bankShots;
    }
}
