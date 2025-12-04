using UnityEngine;
using System;

/// <summary>
/// 펫의 상태를 관리하는 시스템
/// 레벨, 경험치, 행복도 등을 추적하고 보상을 적용
/// </summary>
public class PetStats : MonoBehaviour
{
    [Header("Level System")]
    [Tooltip("현재 레벨")]
    public int currentLevel = 1;

    [Tooltip("현재 경험치")]
    public int currentExperience = 0;

    [Tooltip("레벨업에 필요한 경험치")]
    public int experienceToNextLevel = 100;

    [Tooltip("레벨업 시 필요 경험치 증가량")]
    public int experienceIncreasePerLevel = 50;

    [Header("Happiness System")]
    [Tooltip("현재 행복도 (0-100)")]
    [Range(0, 100)]
    public int currentHappiness = 50;

    [Tooltip("최대 행복도")]
    public int maxHappiness = 100;

    [Header("Pet Info")]
    [Tooltip("펫 이름")]
    public string petName = "My Pet";

    [Tooltip("펫 이미지 (현재 선택된 펫)")]
    public Sprite petSprite;

    [Tooltip("펫 타입 이름")]
    public string petTypeName = "";

    [Header("Save/Load")]
    [Tooltip("PlayerPrefs 키 프리픽스")]
    public string saveKeyPrefix = "PetStats_";

    [Tooltip("자동 저장 활성화")]
    public bool autoSave = true;

    [Header("Debug")]

    // Events
    public Action<int> OnExperienceGained;           // 경험치 획득 시
    public Action<int> OnHappinessChanged;           // 행복도 변경 시
    public Action<int, int> OnLevelUp;               // 레벨업 시 (이전 레벨, 새 레벨)
    public Action<PetLocation> OnLocationRewardApplied; // 장소 보상 적용 시

    // Private
    private LocationManager locationManager;
    private PetSelectionUI petSelectionUI;

    void Start()
    {
        // LocationManager 찾기
        locationManager = FindObjectOfType<LocationManager>();

        if (locationManager != null)
        {
            // 장소 완료 이벤트 구독
            locationManager.OnLocationCompleted += OnLocationCompleted;
        }

        // 저장된 데이터 로드
        LoadStats();

        // 펫 선택 UI 찾아서 이미지 로드 (비활성화된 오브젝트 포함)
        petSelectionUI = FindObjectOfType<PetSelectionUI>(true);
        LoadPetImage();
    }

    void OnDestroy()
    {
        // 이벤트 해제
        if (locationManager != null)
        {
            locationManager.OnLocationCompleted -= OnLocationCompleted;
        }

        // 자동 저장
        if (autoSave)
        {
            SaveStats();
        }
    }

    /// <summary>
    /// 장소 완료 시 보상 적용
    /// </summary>
    void OnLocationCompleted(PetLocation location)
    {
        // 경험치 추가
        AddExperience(location.experienceReward);

        // 행복도 추가
        AddHappiness(location.happinessReward);

        // 보상 적용 이벤트 발생
        OnLocationRewardApplied?.Invoke(location);

        // 자동 저장
        if (autoSave)
        {
            SaveStats();
        }

        // 레벨에 따라 장소 해금
        if (locationManager != null)
        {
            locationManager.UnlockLocationsByLevel(currentLevel);
        }
    }

    /// <summary>
    /// 경험치 추가
    /// </summary>
    public void AddExperience(int amount)
    {
        if (amount <= 0)
            return;

        currentExperience += amount;

        // 이벤트 발생
        OnExperienceGained?.Invoke(amount);

        // 레벨업 체크
        CheckLevelUp();
    }

    /// <summary>
    /// 레벨업 체크 및 처리
    /// </summary>
    void CheckLevelUp()
    {
        while (currentExperience >= experienceToNextLevel)
        {
            LevelUp();
        }
    }

    /// <summary>
    /// 레벨업 처리
    /// </summary>
    void LevelUp()
    {
        int previousLevel = currentLevel;

        // 경험치 소모
        currentExperience -= experienceToNextLevel;

        // 레벨 증가
        currentLevel++;

        // 다음 레벨 필요 경험치 증가
        experienceToNextLevel += experienceIncreasePerLevel;

        // 이벤트 발생
        OnLevelUp?.Invoke(previousLevel, currentLevel);

        // 레벨업 시 행복도 회복
        AddHappiness(10);

        // 자동 저장
        if (autoSave)
        {
            SaveStats();
        }
    }

    /// <summary>
    /// 행복도 추가
    /// </summary>
    public void AddHappiness(int amount)
    {
        int previousHappiness = currentHappiness;

        currentHappiness = Mathf.Clamp(currentHappiness + amount, 0, maxHappiness);

        // 이벤트 발생
        if (currentHappiness != previousHappiness)
        {
            OnHappinessChanged?.Invoke(currentHappiness);
        }
    }

    /// <summary>
    /// 행복도 설정 (직접 값 지정)
    /// </summary>
    public void SetHappiness(int value)
    {
        int previousHappiness = currentHappiness;
        currentHappiness = Mathf.Clamp(value, 0, maxHappiness);

        if (currentHappiness != previousHappiness)
        {
            OnHappinessChanged?.Invoke(currentHappiness);
        }
    }

    /// <summary>
    /// 경험치 진행률 (0-1)
    /// </summary>
    public float GetExperienceProgress()
    {
        return (float)currentExperience / experienceToNextLevel;
    }

    /// <summary>
    /// 행복도 진행률 (0-1)
    /// </summary>
    public float GetHappinessProgress()
    {
        return (float)currentHappiness / maxHappiness;
    }

    /// <summary>
    /// 펫 상태 정보 문자열
    /// </summary>
    public string GetStatusString()
    {
        return $"{petName} - Lv.{currentLevel} | XP: {currentExperience}/{experienceToNextLevel} | Happiness: {currentHappiness}/{maxHappiness}";
    }

    /// <summary>
    /// 행복도 레벨 (매우 슬픔, 슬픔, 보통, 행복, 매우 행복)
    /// </summary>
    public string GetHappinessLevel()
    {
        if (currentHappiness >= 80)
            return "매우 행복";
        else if (currentHappiness >= 60)
            return "행복";
        else if (currentHappiness >= 40)
            return "보통";
        else if (currentHappiness >= 20)
            return "슬픔";
        else
            return "매우 슬픔";
    }

    /// <summary>
    /// 상태 저장
    /// </summary>
    public void SaveStats()
    {
        PlayerPrefs.SetInt(saveKeyPrefix + "Level", currentLevel);
        PlayerPrefs.SetInt(saveKeyPrefix + "Experience", currentExperience);
        PlayerPrefs.SetInt(saveKeyPrefix + "ExperienceToNext", experienceToNextLevel);
        PlayerPrefs.SetInt(saveKeyPrefix + "Happiness", currentHappiness);
        PlayerPrefs.SetString(saveKeyPrefix + "PetName", petName);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 상태 로드
    /// </summary>
    public void LoadStats()
    {
        if (PlayerPrefs.HasKey(saveKeyPrefix + "Level"))
        {
            currentLevel = PlayerPrefs.GetInt(saveKeyPrefix + "Level", 1);
            currentExperience = PlayerPrefs.GetInt(saveKeyPrefix + "Experience", 0);
            experienceToNextLevel = PlayerPrefs.GetInt(saveKeyPrefix + "ExperienceToNext", 100);
            currentHappiness = PlayerPrefs.GetInt(saveKeyPrefix + "Happiness", 50);
            petName = PlayerPrefs.GetString(saveKeyPrefix + "PetName", "My Pet");
        }
    }

    /// <summary>
    /// 상태 초기화
    /// </summary>
    [ContextMenu("Reset Stats")]
    public void ResetStats()
    {
        currentLevel = 1;
        currentExperience = 0;
        experienceToNextLevel = 100;
        currentHappiness = 50;

        if (autoSave)
        {
            SaveStats();
        }
    }

    /// <summary>
    /// 저장 데이터 삭제
    /// </summary>
    [ContextMenu("Delete Save Data")]
    public void DeleteSaveData()
    {
        PlayerPrefs.DeleteKey(saveKeyPrefix + "Level");
        PlayerPrefs.DeleteKey(saveKeyPrefix + "Experience");
        PlayerPrefs.DeleteKey(saveKeyPrefix + "ExperienceToNext");
        PlayerPrefs.DeleteKey(saveKeyPrefix + "Happiness");
        PlayerPrefs.DeleteKey(saveKeyPrefix + "PetName");
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 펫 이미지 로드 (PetSelectionUI에서)
    /// </summary>
    void LoadPetImage()
    {
        Debug.Log($"[PetStats] LoadPetImage 시작 - petSelectionUI: {petSelectionUI != null}");

        if (petSelectionUI != null)
        {
            PetData selectedPet = petSelectionUI.GetSelectedPetData();
            Debug.Log($"[PetStats] GetSelectedPetData 결과: {selectedPet?.petTypeName ?? "NULL"}");

            if (selectedPet != null)
            {
                petSprite = selectedPet.petSprite;
                petTypeName = selectedPet.petTypeName;
                Debug.Log($"[PetStats] 펫 이미지 로드 완료: {petSprite?.name ?? "NULL"}");
            }
            else
            {
                Debug.LogWarning("[PetStats] selectedPet이 NULL - 저장된 펫 정보가 없거나 인덱스가 잘못됨");
            }
        }
        else
        {
            Debug.LogWarning("[PetStats] PetSelectionUI를 찾을 수 없음");
        }
    }

    /// <summary>
    /// 경험치 추가 테스트 (디버그)
    /// </summary>
    [ContextMenu("Test: Add 50 XP")]
    void TestAddExperience()
    {
        AddExperience(50);
    }

    /// <summary>
    /// 행복도 추가 테스트 (디버그)
    /// </summary>
    [ContextMenu("Test: Add 20 Happiness")]
    void TestAddHappiness()
    {
        AddHappiness(20);
    }

    /// <summary>
    /// 레벨업 테스트 (디버그)
    /// </summary>
    [ContextMenu("Test: Force Level Up")]
    void TestLevelUp()
    {
        currentExperience = experienceToNextLevel;
        CheckLevelUp();
    }

}
