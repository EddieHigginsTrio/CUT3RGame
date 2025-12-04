using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// 장소 완료 후 결과 및 보상을 표시하는 UI
/// LocationManager의 OnLocationCompleted 이벤트에 반응
/// </summary>
public class LocationResultUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("LocationManager 참조")]
    public LocationManager locationManager;

    [Header("UI Panels")]
    [Tooltip("결과 화면 전체 패널")]
    public GameObject resultPanel;

    [Header("Result Display")]
    [Tooltip("장소 이름 텍스트")]
    public TextMeshProUGUI locationNameText;

    [Tooltip("완료 메시지 텍스트")]
    public TextMeshProUGUI completionMessageText;

    [Tooltip("행복도 보상 텍스트")]
    public TextMeshProUGUI happinessRewardText;

    [Tooltip("경험치 보상 텍스트")]
    public TextMeshProUGUI experienceRewardText;

    [Header("Buttons")]
    [Tooltip("메인으로 돌아가기 버튼")]
    public Button returnToMainButton;

    [Tooltip("다시 하기 버튼 (선택사항)")]
    public Button retryButton;

    [Header("Animation Settings")]
    [Tooltip("결과 화면 페이드인 애니메이션 사용")]
    public bool useFadeIn = true;

    [Tooltip("페이드인 시간 (초)")]
    public float fadeInDuration = 0.5f;

    [Tooltip("보상 텍스트 애니메이션 사용")]
    public bool animateRewards = true;

    [Tooltip("보상 애니메이션 딜레이 (초)")]
    public float rewardAnimationDelay = 0.3f;

    [Header("Audio")]
    [Tooltip("결과 화면 표시 시 재생할 사운드")]
    public AudioClip resultSound;

    [Tooltip("보상 획득 사운드")]
    public AudioClip rewardSound;

    [Header("Debug")]

    // Private
    private CanvasGroup canvasGroup;
    private AudioSource audioSource;
    private PetLocation completedLocation;

    void Start()
    {
        // LocationManager 찾기
        if (locationManager == null)
        {
            locationManager = FindObjectOfType<LocationManager>();
        }

        if (locationManager == null)
        {
            return;
        }

        // 이벤트 등록
        locationManager.OnLocationCompleted += OnLocationCompleted;

        // CanvasGroup 설정 (페이드 애니메이션용)
        if (useFadeIn && resultPanel != null)
        {
            canvasGroup = resultPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = resultPanel.AddComponent<CanvasGroup>();
            }
        }

        // AudioSource 설정
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && (resultSound != null || rewardSound != null))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // 버튼 이벤트 등록
        if (returnToMainButton != null)
        {
            returnToMainButton.onClick.RemoveAllListeners();
            returnToMainButton.onClick.AddListener(OnReturnToMainClicked);
        }

        if (retryButton != null)
        {
            retryButton.onClick.RemoveAllListeners();
            retryButton.onClick.AddListener(OnRetryClicked);
        }

        // 초기에는 숨김
        HideResultPanel();
    }

    void OnDestroy()
    {
        // 이벤트 해제
        if (locationManager != null)
        {
            locationManager.OnLocationCompleted -= OnLocationCompleted;
        }
    }

    /// <summary>
    /// 장소 완료 시 호출 (LocationManager 이벤트)
    /// </summary>
    void OnLocationCompleted(PetLocation location)
    {
        completedLocation = location;
        ShowResult(location);
    }

    /// <summary>
    /// 결과 화면 표시
    /// </summary>
    public void ShowResult(PetLocation location)
    {
        if (resultPanel == null)
        {
            return;
        }

        // 패널 표시
        resultPanel.SetActive(true);

        // 텍스트 업데이트
        UpdateResultText(location);

        // 애니메이션 시작
        if (useFadeIn)
        {
            StartCoroutine(FadeInResult());
        }
        else
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        // 사운드 재생
        if (audioSource != null && resultSound != null)
        {
            audioSource.PlayOneShot(resultSound);
        }

        // 보상 애니메이션
        if (animateRewards)
        {
            StartCoroutine(AnimateRewards(location));
        }
    }

    /// <summary>
    /// 결과 텍스트 업데이트
    /// </summary>
    void UpdateResultText(PetLocation location)
    {
        // 장소 이름
        if (locationNameText != null)
        {
            locationNameText.text = location.locationName;
        }

        // 완료 메시지
        if (completionMessageText != null)
        {
            string[] completionMessages = {
                "잘했어요!",
                "멋진 시간이었어요!",
                "즐거운 시간 보냈어요!",
                "훌륭해요!",
                "완벽해요!"
            };

            int randomIndex = Random.Range(0, completionMessages.Length);
            completionMessageText.text = completionMessages[randomIndex];
        }

        // 보상 초기화 (애니메이션 전에는 숨김)
        if (happinessRewardText != null)
        {
            if (animateRewards)
            {
                happinessRewardText.text = "";
            }
            else
            {
                happinessRewardText.text = $"행복도 +{location.happinessReward}";
            }
        }

        if (experienceRewardText != null)
        {
            if (animateRewards)
            {
                experienceRewardText.text = "";
            }
            else
            {
                experienceRewardText.text = $"경험치 +{location.experienceReward}";
            }
        }
    }

    /// <summary>
    /// 페이드인 애니메이션
    /// </summary>
    IEnumerator FadeInResult()
    {
        if (canvasGroup == null)
            yield break;

        canvasGroup.alpha = 0f;

        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    /// <summary>
    /// 보상 애니메이션 (순차적으로 표시)
    /// </summary>
    IEnumerator AnimateRewards(PetLocation location)
    {
        // 페이드인 애니메이션 완료 대기
        if (useFadeIn)
        {
            yield return new WaitForSeconds(fadeInDuration);
        }

        // 첫 번째 딜레이
        yield return new WaitForSeconds(rewardAnimationDelay);

        // 행복도 보상 표시
        if (happinessRewardText != null)
        {
            yield return StartCoroutine(AnimateRewardText(
                happinessRewardText,
                $"행복도 +{location.happinessReward}",
                location.happinessReward
            ));
        }

        yield return new WaitForSeconds(rewardAnimationDelay);

        // 경험치 보상 표시
        if (experienceRewardText != null)
        {
            yield return StartCoroutine(AnimateRewardText(
                experienceRewardText,
                $"경험치 +{location.experienceReward}",
                location.experienceReward
            ));
        }
    }

    /// <summary>
    /// 개별 보상 텍스트 애니메이션 (숫자 카운트업 효과)
    /// </summary>
    IEnumerator AnimateRewardText(TextMeshProUGUI textField, string finalText, int targetValue)
    {
        // 사운드 재생
        if (audioSource != null && rewardSound != null)
        {
            audioSource.PlayOneShot(rewardSound);
        }

        // 숫자 카운트업 애니메이션
        float duration = 0.5f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            int currentValue = Mathf.RoundToInt(Mathf.Lerp(0, targetValue, elapsed / duration));

            // 텍스트 타입에 따라 다르게 표시
            if (finalText.Contains("행복도"))
            {
                textField.text = $"행복도 +{currentValue}";
            }
            else if (finalText.Contains("경험치"))
            {
                textField.text = $"경험치 +{currentValue}";
            }
            else
            {
                textField.text = finalText;
            }

            yield return null;
        }

        // 최종 값 설정
        textField.text = finalText;

        // 약간의 스케일 효과
        if (textField != null)
        {
            StartCoroutine(PunchScale(textField.transform, 1.2f, 0.3f));
        }
    }

    /// <summary>
    /// 스케일 펀치 효과
    /// </summary>
    IEnumerator PunchScale(Transform target, float maxScale, float duration)
    {
        Vector3 originalScale = target.localScale;
        float elapsed = 0f;

        // 확대
        while (elapsed < duration * 0.5f)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(1f, maxScale, elapsed / (duration * 0.5f));
            target.localScale = originalScale * scale;
            yield return null;
        }

        // 축소
        elapsed = 0f;
        while (elapsed < duration * 0.5f)
        {
            elapsed += Time.deltaTime;
            float scale = Mathf.Lerp(maxScale, 1f, elapsed / (duration * 0.5f));
            target.localScale = originalScale * scale;
            yield return null;
        }

        target.localScale = originalScale;
    }

    /// <summary>
    /// 결과 패널 숨기기
    /// </summary>
    public void HideResultPanel()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    /// <summary>
    /// "메인으로 돌아가기" 버튼 클릭
    /// </summary>
    void OnReturnToMainClicked()
    {
        // 결과 패널 숨기기
        HideResultPanel();

        // LocationManager에 메인으로 복귀 요청
        if (locationManager != null)
        {
            locationManager.ReturnToMain();
        }
    }

    /// <summary>
    /// "다시 하기" 버튼 클릭
    /// </summary>
    void OnRetryClicked()
    {
        // 결과 패널 숨기기
        HideResultPanel();

        // 같은 장소 다시 시작
        if (locationManager != null && completedLocation != null)
        {
            int locationIndex = locationManager.locations.FindIndex(loc => loc == completedLocation);
            if (locationIndex >= 0)
            {
                locationManager.EnterLocation(locationIndex);
            }
        }
    }

    /// <summary>
    /// 외부에서 결과 화면 강제 표시 (디버그/테스트용)
    /// </summary>
    [ContextMenu("Test Show Result")]
    public void TestShowResult()
    {
        if (locationManager == null || locationManager.locations.Count == 0)
        {
            return;
        }

        // 첫 번째 장소로 테스트
        PetLocation testLocation = locationManager.locations[0];
        ShowResult(testLocation);
    }

    /// <summary>
    /// 결과 화면이 현재 표시 중인지 확인
    /// </summary>
    public bool IsShowing()
    {
        return resultPanel != null && resultPanel.activeSelf;
    }
}
