using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// 게임 시작 시 펫을 선택하고 이름을 지정하는 UI
/// </summary>
public class PetSelectionUI : MonoBehaviour
{
    [Header("Pet Selection")]
    [Tooltip("선택 가능한 펫 데이터 목록")]
    public PetData[] availablePets;

    [Tooltip("선택된 펫 인덱스")]
    private int selectedPetIndex = 0;

    [Header("UI References")]
    [Tooltip("펫 선택 패널")]
    public GameObject selectionPanel;

    [Tooltip("펫 이미지 표시")]
    public Image petDisplayImage;

    [Tooltip("펫 종류 이름 텍스트")]
    public TextMeshProUGUI petTypeNameText;

    [Tooltip("펫 설명 텍스트")]
    public TextMeshProUGUI petDescriptionText;

    [Tooltip("펫 이름 입력 필드")]
    public TMP_InputField petNameInputField;

    [Tooltip("이전 펫 버튼")]
    public Button previousPetButton;

    [Tooltip("다음 펫 버튼")]
    public Button nextPetButton;

    [Tooltip("선택 완료 버튼")]
    public Button confirmButton;

    [Header("References")]
    [Tooltip("PetStats 참조")]
    public PetStats petStats;

    [Header("Settings")]
    [Tooltip("이미 선택했는지 확인하는 PlayerPrefs 키")]
    public string hasSelectedPetKey = "HasSelectedPet";

    // Events
    public Action<PetData, string> OnPetSelected;

    void Start()
    {
        // PetStats 찾기
        if (petStats == null)
        {
            petStats = FindObjectOfType<PetStats>();
        }

        // 버튼 이벤트 등록
        if (previousPetButton != null)
        {
            previousPetButton.onClick.AddListener(SelectPreviousPet);
        }

        if (nextPetButton != null)
        {
            nextPetButton.onClick.AddListener(SelectNextPet);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.AddListener(ConfirmSelection);
        }

        // 기본 펫 이름 설정
        if (petNameInputField != null)
        {
            petNameInputField.text = "My Pet";
        }

        // 이미 펫을 선택했는지 확인
        if (PlayerPrefs.HasKey(hasSelectedPetKey) && PlayerPrefs.GetInt(hasSelectedPetKey) == 1)
        {
            // 이미 선택했으면 패널 숨김
            if (selectionPanel != null)
            {
                selectionPanel.SetActive(false);
            }
        }
        else
        {
            // 처음이면 패널 표시
            if (selectionPanel != null)
            {
                selectionPanel.SetActive(true);
            }

            // 첫 번째 펫 표시
            UpdatePetDisplay();
        }
    }

    /// <summary>
    /// 이전 펫 선택
    /// </summary>
    public void SelectPreviousPet()
    {
        if (availablePets == null || availablePets.Length == 0)
            return;

        selectedPetIndex--;
        if (selectedPetIndex < 0)
        {
            selectedPetIndex = availablePets.Length - 1;
        }

        UpdatePetDisplay();
    }

    /// <summary>
    /// 다음 펫 선택
    /// </summary>
    public void SelectNextPet()
    {
        if (availablePets == null || availablePets.Length == 0)
            return;

        selectedPetIndex++;
        if (selectedPetIndex >= availablePets.Length)
        {
            selectedPetIndex = 0;
        }

        UpdatePetDisplay();
    }

    /// <summary>
    /// 펫 정보 UI 업데이트
    /// </summary>
    void UpdatePetDisplay()
    {
        if (availablePets == null || availablePets.Length == 0 || selectedPetIndex >= availablePets.Length)
            return;

        PetData currentPet = availablePets[selectedPetIndex];

        // 이미지 업데이트
        if (petDisplayImage != null && currentPet.petSprite != null)
        {
            petDisplayImage.sprite = currentPet.petSprite;
        }

        // 종류 이름 업데이트
        if (petTypeNameText != null)
        {
            petTypeNameText.text = currentPet.petTypeName;
        }

        // 설명 업데이트
        if (petDescriptionText != null)
        {
            petDescriptionText.text = currentPet.description;
        }
    }

    /// <summary>
    /// 선택 확정
    /// </summary>
    public void ConfirmSelection()
    {
        if (availablePets == null || availablePets.Length == 0 || selectedPetIndex >= availablePets.Length)
            return;

        PetData selectedPet = availablePets[selectedPetIndex];
        string petName = petNameInputField != null ? petNameInputField.text : "My Pet";

        // 빈 이름 방지
        if (string.IsNullOrWhiteSpace(petName))
        {
            petName = selectedPet.petTypeName;
        }

        // PetStats에 정보 저장
        if (petStats != null)
        {
            petStats.petName = petName;
            petStats.currentHappiness = selectedPet.startingHappiness;
            petStats.petSprite = selectedPet.petSprite;
            petStats.petTypeName = selectedPet.petTypeName;

            // 디버그 로그
            Debug.Log($"[PetSelection] 펫 선택 완료: {petName} ({selectedPet.petTypeName})");
            Debug.Log($"[PetSelection] 스프라이트 저장됨: {(selectedPet.petSprite != null ? selectedPet.petSprite.name : "NULL")}");

            // 펫 타입과 이미지 저장
            PlayerPrefs.SetString("SelectedPetType", selectedPet.petTypeName);
            PlayerPrefs.SetInt("SelectedPetIndex", selectedPetIndex);

            // 저장
            petStats.SaveStats();
        }

        // 선택 완료 플래그 저장
        PlayerPrefs.SetInt(hasSelectedPetKey, 1);
        PlayerPrefs.Save();

        // 이벤트 발생
        OnPetSelected?.Invoke(selectedPet, petName);

        // PetStatsUI 업데이트
        PetStatsUI petStatsUI = FindObjectOfType<PetStatsUI>(true);
        if (petStatsUI != null)
        {
            petStatsUI.UpdateAllUI();
        }

        // 패널 숨기기
        if (selectionPanel != null)
        {
            selectionPanel.SetActive(false);
        }
    }

    /// <summary>
    /// 펫 선택 초기화 (디버그용)
    /// </summary>
    [ContextMenu("Reset Pet Selection")]
    public void ResetPetSelection()
    {
        PlayerPrefs.DeleteKey(hasSelectedPetKey);
        PlayerPrefs.DeleteKey("SelectedPetType");
        PlayerPrefs.DeleteKey("SelectedPetIndex");
        PlayerPrefs.Save();

        if (selectionPanel != null)
        {
            selectionPanel.SetActive(true);
        }

        selectedPetIndex = 0;
        UpdatePetDisplay();
    }

    /// <summary>
    /// 선택된 펫 데이터 가져오기
    /// </summary>
    public PetData GetSelectedPetData()
    {
        if (PlayerPrefs.HasKey("SelectedPetIndex"))
        {
            int index = PlayerPrefs.GetInt("SelectedPetIndex");
            if (availablePets != null && index >= 0 && index < availablePets.Length)
            {
                Debug.Log($"[PetSelection] GetSelectedPetData - Index: {index}, PetData: {availablePets[index]?.petTypeName ?? "NULL"}");
                return availablePets[index];
            }
            else
            {
                Debug.LogWarning($"[PetSelection] GetSelectedPetData 실패 - Index: {index}, availablePets 길이: {availablePets?.Length ?? 0}");
            }
        }
        else
        {
            Debug.LogWarning("[PetSelection] SelectedPetIndex가 PlayerPrefs에 없음");
        }

        return null;
    }

    /// <summary>
    /// 인덱스로 펫 데이터 가져오기
    /// </summary>
    public PetData GetPetDataByIndex(int index)
    {
        if (availablePets != null && index >= 0 && index < availablePets.Length)
        {
            return availablePets[index];
        }
        return null;
    }
}
