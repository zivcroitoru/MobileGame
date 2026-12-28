using TMPro;
using UnityEngine;

public class CoinCounter : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    public void Bind(TMP_Text target)
    {
        label = target;
        Refresh();
    }

    private void Start() => Refresh();

    public void Add(int amount)
    {
        Services.Save.SetInt(
            PlayerProgress.CoinsKey,
            Services.Save.GetInt(PlayerProgress.CoinsKey) + amount
        );

        Refresh();
    }

    // Other UI components can refresh the coin display.
    public void Refresh()
    {
        label.text = Services.Save.GetInt(PlayerProgress.CoinsKey).ToString("N0");
    }
}
