using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// 펫의 상태를 UI로 표시
/// PetStats의 레벨, 경험치, 행복도를 실시간으로 업데이트
/// </summary>
public class PetStatsUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("PetStats 참조")]
    public PetStats petStats;

    [Header("Text Elements")]
    [Tooltip("펫 이름 텍스트")]
    public TextMeshProUGUI petNameText;

    [Tooltip("펫 이미지")]
    public Image petImage;

    [Tooltip("레벨 텍스트")]
    public TextMeshProUGUI levelText;

    [Tooltip("경험치 텍스트 (숫자)")]
    public TextMeshProUGUI experienceText;

    [Tooltip("행복도 텍스트 (숫자)")]
    public TextMeshProUGUI happinessText;

    [Tooltip("행복도 레벨 텍스트 (매우 행복, 행복 등)")]
    public TextMeshProUGUI happinessLevelText;

    [Header("Progress Bars")]
    [Tooltip("경험치 진행 바 (Slider 또는 Image Fill)")]
    public Image experienceBar;

    [Tooltip("행복도 진행 바 (Slider 또는 Image Fill)")]
    public Image happinessBar;

    [Header("Level Up Effect")]
    [Tooltip("레벨업 알림 패널")]
    public GameObject levelUpPanel;

    [Tooltip("레벨업 텍스트")]
    public TextMeshProUGUI levelUpText;

    [Tooltip("레벨업 표시 시간 (초)")]
    public float levelUpDisplayDuration = 2f;

    [Header("Animation")]
    [Tooltip("바 애니메이션 속도")]
    public float barAnimationSpeed = 2f;

    [Tooltip("숫자 카운트업 애니메이션 사용")]
    public bool useCountUpAnimation = true;

    [Header("Colors")]
    [Tooltip("경험치 바 색상")]
    public Color experienceColor = new Color(0.2f, 0.6f, 1f);

    [Tooltip("행복도 바 색상 (높음)")]
    public Color happinessHighColor = new Color(1f, 0.8f, 0.2f);

    [Tooltip("행복도 바 색상 (낮음)")]
    public Color happinessLowColor = new Color(0.8f, 0.2f, 0.2f);

    [Header("Audio")]
    [Tooltip("레벨업 사운드")]
    public AudioClip levelUpSound;

    [Header("Debug")]

    // Private
    private float targetExperienceProgress = 0f;
    private float targetHappinessProgress = 0f;
    private float currentExperienceProgress = 0f;
    private float currentHappinessProgress = 0f;
    private AudioSource audioSource;

    void Start()
    {
        // PetStats 찾기
        if (petStats == null)
        {
            petStats = FindObjectOfType<PetStats>();
        }

        if (petStats == null)
        {
            return;
        }

        // 이벤트 등록
        petStats.OnExperienceGained += OnExperienceGained;
        petStats.OnHappinessChanged += OnHappinessChanged;
        petStats.OnLevelUp += OnLevelUp;

        // AudioSource 설정
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && levelUpSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // 바 색상 설정
        if (experienceBar != null)
        {
            experienceBar.color = experienceColor;
        }

        // 레벨업 패널 숨기기
        if (levelUpPanel != null)
        {
            levelUpPanel.SetActive(false);
        }

        // 펫 이미지 로드 (저장된 펫이 있는 경우)
        LoadSavedPetImage();

        // 초기 UI 업데이트
        UpdateAllUI();
    }

    /// <summary>
    /// 저장된 펫 이미지 로드
    /// </summary>
    void LoadSavedPetImage()
    {
        // PetSelectionUI에서 선택된 펫 데이터 가져오기 (비활성화된 오브젝트 포함)
        PetSelectionUI petSelectionUI = FindObjectOfType<PetSelectionUI>(true);
        if (petSelectionUI != null)
        {
            PetData selectedPet = petSelectionUI.GetSelectedPetData();
            if (selectedPet != null && petStats != null)
            {
                petStats.petSprite = selectedPet.petSprite;
                petStats.petTypeName = selectedPet.petTypeName;
                Debug.Log($"[PetStatsUI] 저장된 펫 이미지 로드됨: {selectedPet.petSprite?.name ?? "NULL"}");
            }
        }
    }

    void OnDestroy()
    {
        // 이벤트 해제
        if (petStats != null)
        {
            petStats.OnExperienceGained -= OnExperienceGained;
            petStats.OnHappinessChanged -= OnHappinessChanged;
            petStats.OnLevelUp -= OnLevelUp;
        }
    }

    void Update()
    {
        // 진행 바 부드러운 애니메이션
        AnimateProgressBars();
    }

    /// <summary>
    /// 모든 UI 업데이트
    /// </summary>
    public void UpdateAllUI()
    {
        if (petStats == null)
            return;

        UpdatePetName();
        UpdateLevel();
        UpdateExperience();
        UpdateHappiness();
    }

    /// <summary>
    /// 펫 이름 업데이트
    /// </summary>
    void UpdatePetName()
    {
        if (petNameText != null)
        {
            petNameText.text = petStats.petName;
        }

        // 펫 이미지 업데이트
        if (petImage != null && petStats.petSprite != null)
        {
            petImage.sprite = petStats.petSprite;
            Debug.Log($"[PetStatsUI] 펫 이미지 업데이트됨: {petStats.petSprite.name}");
        }
        else
        {
            Debug.LogWarning($"[PetStatsUI] 펫 이미지 업데이트 실패 - petImage: {petImage != null}, petSprite: {petStats.petSprite != null}");
        }
    }

    /// <summary>
    /// 레벨 텍스트 업데이트
    /// </summary>
    void UpdateLevel()
    {
        if (levelText != null)
        {
            levelText.text = $"Lv. {petStats.currentLevel}";
        }
    }

    /// <summary>
    /// 경험치 UI 업데이트
    /// </summary>
    void UpdateExperience()
    {
        // 텍스트 업데이트
        if (experienceText != null)
        {
            experienceText.text = $"{petStats.currentExperience} / {petStats.experienceToNextLevel}";
        }

        // 진행 바 목표값 설정
        targetExperienceProgress = petStats.GetExperienceProgress();
    }

    /// <summary>
    /// 행복도 UI 업데이트
    /// </summary>
    void UpdateHappiness()
    {
        // 텍스트 업데이트
        if (happinessText != null)
        {
            happinessText.text = $"{petStats.currentHappiness} / {petStats.maxHappiness}";
        }

        // 행복도 레벨 업데이트
        if (happinessLevelText != null)
        {
            happinessLevelText.text = petStats.GetHappinessLevel();
        }

        // 진행 바 목표값 설정
        targetHappinessProgress = petStats.GetHappinessProgress();

        // 행복도에 따라 바 색상 변경
        if (happinessBar != null)
        {
            happinessBar.color = Color.Lerp(happinessLowColor, happinessHighColor, targetHappinessProgress);
        }
    }

    /// <summary>
    /// 진행 바 애니메이션
    /// </summary>
    void AnimateProgressBars()
    {
        // 경험치 바 애니메이션
        if (experienceBar != null)
        {
            currentExperienceProgress = Mathf.Lerp(
                currentExperienceProgress,
                targetExperienceProgress,
                Time.deltaTime * barAnimationSpeed
            );
            experienceBar.fillAmount = currentExperienceProgress;
        }

        // 행복도 바 애니메이션
        if (happinessBar != null)
        {
            currentHappinessProgress = Mathf.Lerp(
                currentHappinessProgress,
                targetHappinessProgress,
                Time.deltaTime * barAnimationSpeed
            );
            happinessBar.fillAmount = currentHappinessProgress;
        }
    }

    /// <summary>
    /// 경험치 획득 시 (PetStats 이벤트)
    /// </summary>
    void OnExperienceGained(int amount)
    {
        UpdateExperience();
    }

    /// <summary>
    /// 행복도 변경 시 (PetStats 이벤트)
    /// </summary>
    void OnHappinessChanged(int newValue)
    {
        UpdateHappiness();
    }

    /// <summary>
    /// 레벨업 시 (PetStats 이벤트)
    /// </summary>
    void OnLevelUp(int previousLevel, int newLevel)
    {
        // 레벨 텍스트 업데이트
        UpdateLevel();

        // 경험치 바 리셋 (새 레벨 시작)
        currentExperienceProgress = 0f;
        UpdateExperience();

        // 레벨업 알림 표시
        ShowLevelUpNotification(newLevel);

        // 사운드 재생
        if (audioSource != null && levelUpSound != null)
        {
            audioSource.PlayOneShot(levelUpSound);
        }
    }

    /// <summary>
    /// 레벨업 알림 표시
    /// </summary>
    void ShowLevelUpNotification(int newLevel)
    {
        if (levelUpPanel == null)
            return;

        levelUpPanel.SetActive(true);

        if (levelUpText != null)
        {
            levelUpText.text = $"Level Up!\nLv. {newLevel}";
        }

        // 일정 시간 후 숨기기
        StartCoroutine(HideLevelUpNotification());
    }

    /// <summary>
    /// 레벨업 알림 숨기기 코루틴
    /// </summary>
    IEnumerator HideLevelUpNotification()
    {
        yield return new WaitForSeconds(levelUpDisplayDuration);

        if (levelUpPanel != null)
        {
            levelUpPanel.SetActive(false);
        }
    }

    /// <summary>
    /// UI 강제 새로고침 (외부 호출용)
    /// </summary>
    [ContextMenu("Refresh UI")]
    public void RefreshUI()
    {
        UpdateAllUI();
    }

    /// <summary>
    /// 진행 바 즉시 동기화 (애니메이션 없이)
    /// </summary>
    public void SyncProgressBarsImmediately()
    {
        currentExperienceProgress = petStats.GetExperienceProgress();
        currentHappinessProgress = petStats.GetHappinessProgress();

        if (experienceBar != null)
        {
            experienceBar.fillAmount = currentExperienceProgress;
        }

        if (happinessBar != null)
        {
            happinessBar.fillAmount = currentHappinessProgress;
        }
    }
}
