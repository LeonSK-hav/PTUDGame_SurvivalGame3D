using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewMapLocation", menuName = "WorldMap/MapLocationData")]
public class MapLocationData : ScriptableObject
{
    [Header("Identity")]
    public string mapId;
    public string mapName;
    public bool isHome;
    [Tooltip("Tên Scene Unity sẽ load khi đi tới khu vực này (để trống nếu dùng chung scene test)")]
    public string sceneName;

    [Header("Requirements")]
    [Min(1)] public int requiredLevel = 1;
    public List<string> requiredKeyIds = new List<string>();

    [Header("Rewards & Info")]
    [Tooltip("ID chìa khóa có thể tìm thấy tại khu vực này (nếu có)")]
    public string rewardKeyId;
    [Range(1, 3)] public int lootTier = 1;
    public int travelMinutesInGame = 30;
    [TextArea] public string description;

    [Header("Map UI Layout")]
    public Vector2 mapPosition;
    public Sprite previewImage;
}
