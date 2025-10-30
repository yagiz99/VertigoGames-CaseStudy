using UnityEngine;
using System.Threading.Tasks;
using DG.Tweening;
using System.Collections.Generic;
using System.Linq;

public class WheelController : MonoBehaviour
{
    [Header("References")]
    // References to the wheel transform, game manager, and slice components
    [SerializeField] private RectTransform wheelTransform;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private Slice[] slices;

    [Header("Data Pools")]
    // Different sets of SliceData based on zone type (Default, Safe, Super)
    [SerializeField] private SliceData[] defaultZoneSliceData;
    [SerializeField] private SliceData[] safeZoneSliceData;
    [SerializeField] private SliceData[] superZoneSliceData;
    
    [Header("Settings")]
    // Spin behavior configuration (duration, easing curve, rotation range)
    [SerializeField] private float spinDuration = 3f;
    [SerializeField] private AnimationCurve spinEase = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private int minFullRotations = 3;
    [SerializeField] private int maxFullRotations = 5;
    [SerializeField] private int topIndexOffset = 0; // Offset correction for indicator alignment

    // Runtime state control
    private bool isSpinning;

    // Returns the current number of slices assigned to the wheel
    private int SliceCount => slices != null ? slices.Length : 0;

    private void Awake()
    {
        // Initialize the wheel with slice data based on the current zone state
        AssignRandomSliceData(gameManager.ZoneState);
    }

    /// <summary>
    /// Assigns randomized slice data for the current zone type.
    /// Called at the start of each spin.
    /// </summary>
    public void AssignRandomSliceData(ZoneState zoneState)
    {
        if (!ValidateSetup())
        {
            Debug.LogWarning("[WheelController] Setup invalid: slices or data pools are null or empty.");
            return;
        }

        // Copy the corresponding data pool based on zone type
        List<SliceData> pool = GetSliceDataPool(zoneState);
        if (pool == null || pool.Count == 0)
        {
            Debug.LogWarning($"[WheelController] No slice data available for zone {zoneState}.");
            return;
        }

        // Randomly populate all slices from the pool
        PopulateSlicesFromPool(pool);

        // Ensure there is at least one bomb in Default Zone
        if (zoneState == ZoneState.DefaultZone)
        {
            EnsureAtLeastOneBomb(pool);
        }

        Debug.Log($"[WheelController] Slice data assigned for {zoneState}. Updated {SliceCount} slices.");
    }

    /// <summary>
    /// Returns a copy of the correct SliceData pool depending on the given zone type.
    /// </summary>
    public List<SliceData> GetSliceDataPool(ZoneState zoneState)
    {
        switch (zoneState)
        {
            case ZoneState.DefaultZone:
                return new List<SliceData>(defaultZoneSliceData ?? new SliceData[0]);
            case ZoneState.SafeZone:
                return new List<SliceData>(safeZoneSliceData ?? new SliceData[0]);
            case ZoneState.SuperZone:
                return new List<SliceData>(superZoneSliceData ?? new SliceData[0]);
            default:
                return new List<SliceData>();
        }
    }

    /// <summary>
    /// Randomly assigns slice data from the given pool to all slices.
    /// Bomb slices are removed from the pool once used.
    /// </summary>
    private void PopulateSlicesFromPool(List<SliceData> pool)
    {
        for (int i = 0; i < SliceCount; i++)
        {
            if (pool.Count == 0)
            {
                Debug.LogWarning("[WheelController] Pool exhausted before filling all slices.");
                break;
            }

            int randomIndex = Random.Range(0, pool.Count);
            SliceData selectedData = pool[randomIndex];

            // Update the slice's UI and internal data
            slices[i].UpdateSliceData(selectedData, gameManager.CurrentZone);

            // Remove bomb data from pool to prevent duplicates
            if (selectedData.isBomb)
            {
                pool.RemoveAt(randomIndex);
            }
        }
    }

    /// <summary>
    /// Ensures at least one bomb slice exists in Default Zone.
    /// If not, randomly assigns one bomb manually.
    /// </summary>
    private void EnsureAtLeastOneBomb(List<SliceData> originalPool)
    {
        bool chosenBombExists = slices.Any(s => s != null && s.IsBomb);
        if (chosenBombExists) return;

        int randomSliceIndex = Random.Range(0, SliceCount);

        // Search for bomb data in the pool
        for (int i = 0; i < originalPool.Count; i++)
        {
            if (originalPool[i].isBomb)
            {
                SliceData bombData = originalPool[i];
                slices[randomSliceIndex].UpdateSliceData(bombData, gameManager.CurrentZone);
                Debug.Log($"[WheelController] No bomb found — assigned bomb to slice {randomSliceIndex}.");
                return;
            }
        }

        // If no bomb data exists, just log a warning
        Debug.LogWarning("[WheelController] Unable to ensure a bomb in DefaultZone: no bomb data in pool.");
    }

    /// <summary>
    /// Spins the wheel using DOTween and returns the SliceData under the indicator when it stops.
    /// </summary>
    public async Task<SliceData> SpinAsync()
    {
        if (isSpinning) return null;
        if (!ValidateSetup()) return null;

        isSpinning = true;

        // Shuffle slices before each spin
        AssignRandomSliceData(gameManager.ZoneState);

        float startAngle = wheelTransform.eulerAngles.z;
        float sliceAngle = 360f / SliceCount;

        // Randomly select an additional offset angle
        int extraSteps = Random.Range(0, SliceCount);
        float extraRotation = sliceAngle * extraSteps;

        float fullRotations = Random.Range(minFullRotations, Mathf.Max(maxFullRotations, minFullRotations));
        float totalRotation = (360f * fullRotations) + extraRotation;

        // Animate rotation using DOTween
        await wheelTransform
            .DORotate(new Vector3(0, 0, -(startAngle + totalRotation)), spinDuration, RotateMode.FastBeyond360)
            .SetEase(spinEase)
            .AsyncWaitForCompletion();

        isSpinning = false;

        // Determine the result slice under the indicator
        SliceData result = GetSliceUnderIndicator(startAngle, totalRotation);
        return result;
    }

    /// <summary>
    /// Calculates the final slice index under the indicator after rotation completes.
    /// </summary>
    private int GetSliceIndex(float startAngle, float totalAngle)
    {
        if (SliceCount == 0) return 0;

        float sliceAngle = 360f / SliceCount;
        float finalRotation = (startAngle + totalAngle) % 360f;

        // Adjust for counterclockwise rotation direction
        finalRotation = (360f - finalRotation) % 360f;

        int sliceIndex = Mathf.RoundToInt(finalRotation / sliceAngle) % SliceCount;
        return sliceIndex;
    }

    /// <summary>
    /// Retrieves the SliceData object currently under the indicator.
    /// Applies topIndexOffset for alignment corrections.
    /// </summary>
    private SliceData GetSliceUnderIndicator(float startAngle, float totalAngle)
    {
        int sliceIndex = GetSliceIndex(startAngle, totalAngle);
        sliceIndex = (sliceIndex + topIndexOffset) % SliceCount;
        return slices[sliceIndex].data;
    }

    /// <summary>
    /// Validates that all required references and slice data are properly assigned.
    /// </summary>
    private bool ValidateSetup()
    {
        if (slices == null || slices.Length == 0) return false;
        if (wheelTransform == null) return false;
        if (gameManager == null) return false;
        return true;
    }
}
