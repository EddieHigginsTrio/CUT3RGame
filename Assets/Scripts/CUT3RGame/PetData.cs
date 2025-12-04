using UnityEngine;

/// <summary>
/// 펫의 기본 데이터를 저장하는 ScriptableObject
/// 펫의 이름, 이미지(스프라이트)를 보관
/// </summary>
[CreateAssetMenu(fileName = "NewPetData", menuName = "CUT3RGame/Pet Data", order = 1)]
public class PetData : ScriptableObject
{
    [Header("Pet Info")]
    [Tooltip("펫의 종류 이름 (예: 강아지, 고양이)")]
    public string petTypeName = "Pet";

    [Tooltip("펫의 기본 설명")]
    [TextArea(3, 5)]
    public string description = "귀여운 펫입니다.";

    [Header("Visual")]
    [Tooltip("펫의 이미지 (UI에 표시될 스프라이트)")]
    public Sprite petSprite;

    [Tooltip("펫의 아이콘 (작은 크기)")]
    public Sprite petIcon;

    [Header("Starting Stats")]
    [Tooltip("시작 행복도")]
    [Range(0, 100)]
    public int startingHappiness = 50;
}
