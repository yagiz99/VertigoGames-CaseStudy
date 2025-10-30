using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;

public class Slice : MonoBehaviour
{
    [Header("UI References")]
    // References to UI elements that display the slice's icon and reward amount
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI rewardAmountText;

    [Header("Runtime Data")]
    // Runtime properties for the current slice
    [SerializeField] private string sliceName;
    [SerializeField] private Sprite icon;
    [SerializeField] private int rewardAmount;
    [SerializeField] private int totalRewardAmount;
    [SerializeField] private bool isBomb;

    // Read-only property to check if this slice is a bomb
    public bool IsBomb => isBomb;

    [Header("Assigned Slice Data (ScriptableObject)")]
    // The ScriptableObject assigned to this slice during gameplay
    public SliceData data; // The assigned ScriptableObject for this spin

    // Defines random bonus multiplier range for rewards
    private const int MinBonusRate = 1;
    private const int MaxBonusRate = 3;

    private void Awake()
    {
        // Automatically find UI references if not assigned in the Inspector
        if (iconImage == null)
        {
            iconImage = GetComponent<Image>();
        }

        if (rewardAmountText == null)
        {
            rewardAmountText = GetComponentInChildren<TextMeshProUGUI>();
        }  
    }

    /// <summary>
    /// Assigns new SliceData and updates the visual UI for this slice.
    /// </summary>
    public void UpdateSliceData(SliceData sliceData, int currentZone)
    {
        // Safety check for null data
        if (sliceData == null)
        {
            Debug.LogWarning($"[Slice] Null SliceData assigned -> {gameObject.name}");
            return;
        }

        // Calculate random bonus based on defined range
        int bonusRate = Random.Range(MinBonusRate, MaxBonusRate);

        // Update local runtime data from the provided ScriptableObject
        sliceName = sliceData.sliceName;
        icon = sliceData.icon;
        rewardAmount = sliceData.rewardAmount * currentZone * bonusRate;
        totalRewardAmount = sliceData.totalRewardAmount;
        isBomb = sliceData.isBomb;

        // Update the visual icon and reward text in the UI
        if (iconImage != null)
            iconImage.sprite = icon;

        if (rewardAmountText != null)
            rewardAmountText.text = "x" + rewardAmount.ToSafeString();

        // Instead of reusing the original ScriptableObject,
        // create or update a copy to hold this slice’s runtime state
        if (data == null)
            data = ScriptableObject.CreateInstance<SliceData>();

        data.sliceName = sliceName;
        data.icon = icon;
        data.rewardAmount = rewardAmount;
        data.totalRewardAmount = totalRewardAmount;
        data.isBomb = isBomb;
    }
}
