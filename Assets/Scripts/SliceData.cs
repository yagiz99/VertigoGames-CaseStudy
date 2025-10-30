using UnityEngine;

[CreateAssetMenu(menuName = "Slice/Slice Data", fileName = "SliceData")]
    public class SliceData : ScriptableObject {
    public string sliceName;
    public Sprite icon;
    public int rewardAmount;
    public int totalRewardAmount;
    public bool isBomb;
}
