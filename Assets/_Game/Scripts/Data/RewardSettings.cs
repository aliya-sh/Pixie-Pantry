using UnityEngine;

/// <summary>How many coins a run pays. Kept in GameConfig so it is tuned in the Inspector.</summary>
[System.Serializable]
public class RewardSettings
{
    [Tooltip("Coins for clearing a level.")]
    [SerializeField, Min(0)] private int winCoins = 30;
    [Tooltip("Extra coins for every star.")]
    [SerializeField, Min(0)] private int coinsPerStar = 10;
    [Tooltip("Coins for a lost run, so trying is never wasted.")]
    [SerializeField, Min(0)] private int loseCoins = 10;
    [Tooltip("The mock rewarded ad multiplies the run's coins by this.")]
    [SerializeField, Min(1)] private int adMultiplier = 2;

    public int WinCoins => winCoins;
    public int CoinsPerStar => coinsPerStar;
    public int LoseCoins => loseCoins;
    public int AdMultiplier => adMultiplier;
}
