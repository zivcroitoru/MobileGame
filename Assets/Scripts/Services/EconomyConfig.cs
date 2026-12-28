using UnityEngine;

[CreateAssetMenu(
    fileName = "EconomyConfig",
    menuName = "Paw Path/Economy Config")]
public class EconomyConfig : ScriptableObject
{
    [Header("Level Rewards")]
    public int winReward;
    public int loseReward;

    [Header("Upgrades")]
    public int upgradeBasePrice;
    public float upgradeGrowthMultiplier;
    public int rewardBonusPerLevel;

    [Header("Extra Moves")]
    public int moveBasePrice;
    public float moveGrowthMultiplier;
    public int movesPerUpgrade;
    public int maxMoveUpgrades;

    // Zero once every move upgrade is owned.
    public int GetMovePrice(int currentLevel) => currentLevel >= maxMoveUpgrades ? 0 :
        Mathf.CeilToInt(moveBasePrice * Mathf.Pow(moveGrowthMultiplier, currentLevel));

    // Calculates the cost of the next upgrade.
    public int GetUpgradePrice(int currentLevel)
    {
        return Mathf.CeilToInt(
            upgradeBasePrice *
            Mathf.Pow(upgradeGrowthMultiplier, currentLevel)
        );
    }
}