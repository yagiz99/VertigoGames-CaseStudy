using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Unity.VisualScripting;
using UnityEngine.UI; 

public class GameManager : MonoBehaviour
{   
    // === PUBLIC PROPERTIES ===
    // Provides read-only access to the current zone state and number
    public ZoneState ZoneState => zoneState;
    public int CurrentZone => currentZone;

    [Header("References")]
    // References to essential game components
    [SerializeField] private WheelController wheel;
    [SerializeField] private UIManager uiManager;

    [Header("Zone Settings")]
    // Zone configuration values
    [SerializeField] private int safeZoneInterval = 5;
    [SerializeField] private int superZoneInterval = 30;
    private ZoneState zoneState = ZoneState.DefaultZone;
    private int currentZone = 1;
    private readonly string[] zoneNames = { "DEFAULT SPIN", "SILVER SPIN", "GOLDEN SPIN" };

    [Header("UI Buttons")]
    // UI button references (assigned automatically)
    [SerializeField] private Button spinButton;
    [SerializeField] private Button giveUpButton1;
    [SerializeField] private Button giveUpButton2;

    [Header("Inventory")]
    // Stores all collected rewards
    public List<SliceData> rewards = new();

    // Called automatically in the Editor when script values are modified.
    // Used to automatically find and assign button references.
    private void OnValidate()
    {
        if (spinButton == null)
        {
            spinButton = GameObject.Find("ui_button_spin")?.GetComponent<Button>();
        }

        if (giveUpButton1 == null)
        {
            giveUpButton1 = GameObject.Find("ui_button_give_up_1")?.GetComponent<Button>();
        }

        if (giveUpButton2 == null)
        {
            giveUpButton2 = GameObject.Find("ui_button_give_up_2")?.GetComponent<Button>();
        }
    }
    
    private void Awake()
    {
        // Attach button listeners at runtime (instead of using Unity's OnClick in the Inspector)
        if (spinButton != null)
        {
            spinButton.onClick.AddListener(OnSpinButton);
        }

        if (giveUpButton1 != null)
        {
            giveUpButton1.onClick.AddListener(OnGiveUpButton);
        }

        if (giveUpButton2 != null)
        {
            giveUpButton2.onClick.AddListener(OnGiveUpButton);
        }
    }

    private void OnDestroy()
    {
        // Remove listeners to prevent memory leaks or duplicate bindings
        if (spinButton != null)
        {
            spinButton.onClick.RemoveListener(OnSpinButton);
        }
            
        if (giveUpButton1 != null)
        {
            giveUpButton1.onClick.RemoveListener(OnGiveUpButton);
        }
            
        if (giveUpButton2 != null)
        {
            giveUpButton2.onClick.RemoveListener(OnGiveUpButton);
        }     
    }

    // Determines and sets the current zone state based on the current zone index
    private void SetZoneState(int zone)
    {
        if (IsSuperZone(zone))
        {
            zoneState = ZoneState.SuperZone;
            Debug.Log("Super Zone — Big rewards, no bombs!");
        }

        else if (IsSafeZone(zone))
        {
            zoneState = ZoneState.SafeZone;
            Debug.Log("Safe Zone — No bombs this round!");
        }

        else
        {
            zoneState = ZoneState.DefaultZone;
            Debug.Log("Default Zone — Common rewards, with bomb!");
        }
    }

    // Returns true if the given zone number is a Safe Zone
    private bool IsSafeZone(int zone) =>
        zone % safeZoneInterval == 0 && zone % superZoneInterval != 0;

    // Returns true if the given zone number is a Super Zone
    private bool IsSuperZone(int zone) =>
        zone % superZoneInterval == 0 && zone % safeZoneInterval != 0;

    // Updates UI visuals and text based on the current zone state
    private void UpdateZoneUI(ZoneState state)
    {
        int index = (int)state;
        uiManager.UpdateUI(
            zoneNames[index],
            uiManager.WheelSprites[index],
            uiManager.IndicatorSprites[index]
        );
    }

    // Handles the outcome of a spin and processes rewards or penalties
    private void HandleSpinResult(SliceData result)
    {
        if (result.isBomb)
        {
            HandleBombHit();
        }

        else
        {
            UpdateRewards(result);
            currentZone++;
        }
    }

    // Triggered when the player hits a bomb result — resets progress and clears rewards
    private void HandleBombHit()
    {
        Debug.Log("Bomb hit! All rewards lost!");

        foreach (var reward in rewards)
        {
            reward.totalRewardAmount = 0;
        }

        rewards.Clear();
        currentZone = 1;
        uiManager.GiveUpButton.SetActive(true);
        StartCoroutine(ExplodeSequence());
    }

    // Updates or adds rewards based on the current spin result
    private void UpdateRewards(SliceData sliceData)
    {
        if (sliceData == null) return;

        var existing = rewards.Find(r => r.sliceName == sliceData.sliceName);
        if (existing != null)
        {
            existing.totalRewardAmount += sliceData.rewardAmount;
            DisplayRewardInfo(existing);
        }
        else
        {
            sliceData.totalRewardAmount += sliceData.rewardAmount;
            rewards.Add(sliceData);
            DisplayRewardInfo(sliceData);
        }
    }

    // Displays reward information on the UI
    private void DisplayRewardInfo(SliceData data)
    {
        uiManager.RewardsInfoText.text = $"YOU HAVE {data.totalRewardAmount.ToSafeString()} {data.sliceName} IN YOUR INVENTORY";
    }

    // Handles the visual and time-scale effects when a bomb explodes
    private IEnumerator ExplodeSequence()
    {
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);

            uiManager.FadeImage.color = Color.Lerp(Color.clear, Color.black, t);
            uiManager.BombText.color = Color.Lerp(Color.clear, Color.white, t);
            uiManager.BombImage.color = Color.Lerp(Color.clear, Color.white, t);

            Time.timeScale = 1f - t;
            elapsed += Time.deltaTime;

            yield return null;
        }

        Time.timeScale = 1f;
    }

    // Checks whether all critical references are correctly assigned
    private bool ValidateReferences()
    {
        if (wheel == null || uiManager == null)
        {
            Debug.LogError("Missing reference(s): WheelController or UIManager is not assigned!");
            return false;
        }

        return true;
    }

    // Called when the Spin button is pressed
    public async void OnSpinButton()
    {
        if (!ValidateReferences()) return;

        Debug.Log($"Zone {currentZone} started...");

        SetZoneState(currentZone);
        UpdateZoneUI(zoneState);

        SliceData result = await wheel.SpinAsync();
        if (result == null) return;

        HandleSpinResult(result);
    }
    
    // Called when any Give Up button is pressed — exits play mode or quits the app
    public void OnGiveUpButton()
    {
        #if UNITY_EDITOR
            EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
