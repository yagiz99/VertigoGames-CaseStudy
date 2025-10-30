using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Wheel & Indicator")]
    // References to the main wheel and indicator images in the UI
    [SerializeField] private Image wheelImage;
    [SerializeField] private Image indicatorImage;

    [Header("Effects & Bomb UI")]
    // Visual elements used for fade and bomb explosion effects
    [SerializeField] private Image fadeImage;
    [SerializeField] private Image bombImage;

    [Header("Texts")]
    // Text components that display zone state, reward info, and bomb warnings
    [SerializeField] private TextMeshProUGUI zoneStateText;
    [SerializeField] private TextMeshProUGUI rewardsInfoText;
    [SerializeField] private TextMeshProUGUI bombText;

    [Header("Sprites")]
    // Sprite sets used for different zone states (default, silver, golden)
    [SerializeField] private Sprite[] wheelSprites;
    [SerializeField] private Sprite[] indicatorSprites;

    [Header("Buttons")]
    // "Give Up" button shown after certain game events (e.g., bomb hit)
    [SerializeField] private GameObject giveUpButton;

    // Public read-only properties for controlled external access
    public Image FadeImage => fadeImage;
    public Image BombImage => bombImage;
    public TextMeshProUGUI RewardsInfoText => rewardsInfoText;
    public TextMeshProUGUI BombText => bombText;
    public GameObject GiveUpButton => giveUpButton;
    public Sprite[] WheelSprites => wheelSprites;
    public Sprite[] IndicatorSprites => indicatorSprites;

    /// <summary>
    /// Updates the main UI visuals based on the current zone state.
    /// </summary>
    public void UpdateUI(string zoneText, Sprite wheelSprite, Sprite indicatorSprite)
    {
        // Update the zone title text
        if (zoneStateText != null)
        {
            zoneStateText.text = zoneText;
        }
        
        // Update the wheel sprite image
        if (wheelImage != null && wheelSprite != null)
        {
            wheelImage.sprite = wheelSprite;
        }
            
        // Update the indicator sprite image
        if (indicatorImage != null && indicatorSprite != null)
        {
            indicatorImage.sprite = indicatorSprite;
        }     
    }
}
