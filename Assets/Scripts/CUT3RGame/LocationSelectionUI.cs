using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// 메인 화면에서 장소 선택 UI를 표시
/// LocationManager와 연동하여 해금된 장소들을 버튼으로 보여줌
/// </summary>
public class LocationSelectionUI : MonoBehaviour
{
    [Header("References")]
    [Tooltip("LocationManager 참조")]
    public LocationManager locationManager;

    [Header("UI Elements")]
    [Tooltip("장소 버튼들이 생성될 부모 컨테이너")]
    public Transform buttonContainer;

    [Tooltip("장소 버튼 프리팹")]
    public GameObject locationButtonPrefab;

    [Header("UI Panels")]
    [Tooltip("메인 화면 UI 패널")]
    public GameObject mainPanel;

    [Tooltip("장소 선택 패널 (버튼들이 있는 곳)")]
    public GameObject selectionPanel;

    [Header("Layout Settings")]
    [Tooltip("버튼 간격 (Vertical Layout Group 사용 시)")]
    public float buttonSpacing = 20f;

    [Tooltip("그리드 레이아웃 사용 여부")]
    public bool useGridLayout = true;

    [Tooltip("그리드 열 개수")]
    public int gridColumns = 4;

    [Header("Debug")]
    public bool showDebugInfo = true;

    // Private
    private List<GameObject> spawnedButtons = new List<GameObject>();

    void Start()
    {
        // LocationManager 찾기
        if (locationManager == null)
        {
            locationManager = FindObjectOfType<LocationManager>();
        }

        if (locationManager == null)
        {
            Debug.LogError("LocationSelectionUI: LocationManager not found!");
            return;
        }

        // Button Container 확인
        if (buttonContainer == null)
        {
            Debug.LogError("LocationSelectionUI: Button Container not assigned! Please assign the Content GameObject in Inspector.");
            return;
        }

        // 이벤트 등록
        locationManager.OnEnteredMainLocation += OnMainLocationEntered;
        locationManager.OnEnteredLocation += OnLocationEntered;
        locationManager.OnLocationUnlocked += OnLocationUnlocked;

        // 레이아웃 설정
        SetupLayout();

        // Start()에서는 초기화만 하고 버튼 생성은 하지 않음
        // 버튼 생성은 OnMainLocationEntered 이벤트에서 처리됨
    }

    void OnDestroy()
    {
        // 이벤트 해제
        if (locationManager != null)
        {
            locationManager.OnEnteredMainLocation -= OnMainLocationEntered;
            locationManager.OnEnteredLocation -= OnLocationEntered;
            locationManager.OnLocationUnlocked -= OnLocationUnlocked;
        }
    }

    /// <summary>
    /// 컨테이너에 레이아웃 설정
    /// </summary>
    void SetupLayout()
    {
        if (buttonContainer == null)
            return;

        // Content의 RectTransform 초기화 (위치 리셋)
        RectTransform contentRect = buttonContainer.GetComponent<RectTransform>();
        if (contentRect != null)
        {
            // Anchor를 Stretch로 설정 (부모 전체를 채움)
            contentRect.anchorMin = new Vector2(0f, 0f);  // Left-Bottom
            contentRect.anchorMax = new Vector2(1f, 1f);  // Right-Top
            contentRect.pivot = new Vector2(0.5f, 1f);    // Top-Center

            // 위치/오프셋 리셋
            contentRect.offsetMin = Vector2.zero;  // Left, Bottom = 0
            contentRect.offsetMax = Vector2.zero;  // Right, Top = 0
        }

        if (useGridLayout)
        {
            // Grid Layout 설정
            GridLayoutGroup grid = buttonContainer.GetComponent<GridLayoutGroup>();
            if (grid == null)
            {
                grid = buttonContainer.gameObject.AddComponent<GridLayoutGroup>();
            }

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = gridColumns;
            grid.spacing = new Vector2(buttonSpacing, buttonSpacing);
            grid.cellSize = new Vector2(300f, 150f);
            grid.childAlignment = TextAnchor.MiddleRight;
        }
        else
        {
            // Vertical Layout 설정
            VerticalLayoutGroup vertical = buttonContainer.GetComponent<VerticalLayoutGroup>();
            if (vertical == null)
            {
                vertical = buttonContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            }

            vertical.spacing = buttonSpacing;
            vertical.childAlignment = TextAnchor.UpperCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = false;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
        }
    }

    /// <summary>
    /// 장소 버튼들 새로고침
    /// </summary>
    public void RefreshLocationButtons()
    {
        // 기존 버튼 제거
        ClearButtons();

        if (locationManager == null)
        {
            Debug.LogError("LocationSelectionUI: LocationManager is null in RefreshLocationButtons");
            return;
        }

        // 모든 장소에 대해 버튼 생성
        for (int i = 0; i < locationManager.locations.Count; i++)
        {
            PetLocation location = locationManager.locations[i];
            bool isUnlocked = locationManager.IsLocationUnlocked(i);
            CreateLocationButton(location, i, isUnlocked);
        }
    }

    /// <summary>
    /// 장소 버튼 생성
    /// </summary>
    void CreateLocationButton(PetLocation location, int locationIndex, bool isUnlocked)
    {
        if (buttonContainer == null)
        {
            Debug.LogError("LocationSelectionUI: Button container not assigned!");
            return;
        }

        GameObject buttonObj;

        // 프리팹이 있으면 사용, 없으면 기본 버튼 생성
        if (locationButtonPrefab != null)
        {
            buttonObj = Instantiate(locationButtonPrefab, buttonContainer);
        }
        else
        {
            buttonObj = CreateDefaultButton();
            buttonObj.transform.SetParent(buttonContainer, false);
        }

        buttonObj.name = $"Btn_{location.locationName}";

        // 버튼 컴포넌트 설정
        Button button = buttonObj.GetComponent<Button>();
        if (button == null)
        {
            button = buttonObj.AddComponent<Button>();
        }

        // 버튼 클릭 이벤트
        int index = locationIndex; // 클로저를 위한 로컬 변수
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => OnLocationButtonClicked(index));

        // 버튼 활성화/비활성화
        button.interactable = isUnlocked;

        // 텍스트 설정
        SetButtonText(buttonObj, location, isUnlocked);

        // 아이콘 설정 (있다면)
        if (location.locationIcon != null)
        {
            SetButtonIcon(buttonObj, location.locationIcon);
        }

        spawnedButtons.Add(buttonObj);
    }

    /// <summary>
    /// 기본 버튼 생성 (프리팹이 없을 때)
    /// </summary>
    GameObject CreateDefaultButton()
    {
        GameObject buttonObj = new GameObject("LocationButton");

        // Image 컴포넌트 (배경)
        Image image = buttonObj.AddComponent<Image>();
        image.color = new Color(0.2f, 0.6f, 0.8f, 1f);

        // Button 컴포넌트
        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = image;

        // RectTransform 설정
        RectTransform rectTransform = buttonObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(300f, 150f);

        // 텍스트 자식 오브젝트
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);

        TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
        text.text = "Location";
        text.fontSize = 24;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = new Vector2(10, 10);
        textRect.offsetMax = new Vector2(-10, -10);

        return buttonObj;
    }

    /// <summary>
    /// 버튼 텍스트 설정
    /// </summary>
    void SetButtonText(GameObject buttonObj, PetLocation location, bool isUnlocked)
    {
        // TextMeshProUGUI 찾기 (자식 오브젝트 포함)
        TextMeshProUGUI[] texts = buttonObj.GetComponentsInChildren<TextMeshProUGUI>();

        if (texts.Length > 0)
        {
            string displayText = isUnlocked
                ? $"{location.locationName}\n{location.description}"
                : $"🔒 {location.locationName}\n(Level {location.requiredLevel} 필요)";

            texts[0].text = displayText;

            // 잠긴 장소는 어둡게
            if (!isUnlocked)
            {
                texts[0].color = new Color(0.5f, 0.5f, 0.5f, 1f);
            }
        }
        else
        {
            // Text 컴포넌트 폴백
            Text[] legacyTexts = buttonObj.GetComponentsInChildren<Text>();
            if (legacyTexts.Length > 0)
            {
                string displayText = isUnlocked
                    ? $"{location.locationName}\n{location.description}"
                    : $"🔒 {location.locationName}\n(Level {location.requiredLevel} 필요)";

                legacyTexts[0].text = displayText;

                if (!isUnlocked)
                {
                    legacyTexts[0].color = new Color(0.5f, 0.5f, 0.5f, 1f);
                }
            }
        }
    }

    /// <summary>
    /// 버튼 아이콘 설정
    /// </summary>
    void SetButtonIcon(GameObject buttonObj, Sprite icon)
    {
        // "Icon"이라는 이름의 Image 컴포넌트 찾기
        Image[] images = buttonObj.GetComponentsInChildren<Image>();

        foreach (Image img in images)
        {
            if (img.gameObject.name == "Icon")
            {
                img.sprite = icon;
                return;
            }
        }

        // Icon 오브젝트가 없으면 생성
        GameObject iconObj = new GameObject("Icon");
        iconObj.transform.SetParent(buttonObj.transform, false);

        Image iconImage = iconObj.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.preserveAspect = true;

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.1f, 0.5f);
        iconRect.anchorMax = new Vector2(0.3f, 0.9f);
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// 기존 버튼들 제거
    /// </summary>
    void ClearButtons()
    {
        foreach (GameObject btn in spawnedButtons)
        {
            if (btn != null)
            {
                Destroy(btn);
            }
        }
        spawnedButtons.Clear();
    }

    /// <summary>
    /// 장소 버튼 클릭 시
    /// </summary>
    void OnLocationButtonClicked(int locationIndex)
    {
        if (locationManager == null)
            return;

        // 장소로 이동
        locationManager.EnterLocation(locationIndex);
    }

    /// <summary>
    /// 메인 화면 진입 시 (LocationManager 이벤트)
    /// </summary>
    void OnMainLocationEntered()
    {
        // UI 표시
        ShowMainUI();

        // 버튼 새로고침 (해금 상태 변경 반영)
        RefreshLocationButtons();
    }

    /// <summary>
    /// 장소 진입 시 (LocationManager 이벤트)
    /// </summary>
    void OnLocationEntered(PetLocation location)
    {
        // UI 숨기기
        HideMainUI();
    }

    /// <summary>
    /// 장소 해금 시 (LocationManager 이벤트)
    /// </summary>
    void OnLocationUnlocked(PetLocation location)
    {
        // 버튼 새로고침
        RefreshLocationButtons();
    }

    /// <summary>
    /// 메인 UI 표시
    /// </summary>
    public void ShowMainUI()
    {
        if (mainPanel != null)
        {
            mainPanel.SetActive(true);
        }

        if (selectionPanel != null)
        {
            selectionPanel.SetActive(true);
        }
    }

    /// <summary>
    /// 메인 UI 숨기기
    /// </summary>
    public void HideMainUI()
    {
        if (mainPanel != null)
        {
            mainPanel.SetActive(false);
        }

        if (selectionPanel != null)
        {
            selectionPanel.SetActive(false);
        }
    }

    /// <summary>
    /// 특정 장소로 이동 (외부에서 호출 가능)
    /// </summary>
    public void GoToLocation(int locationIndex)
    {
        OnLocationButtonClicked(locationIndex);
    }

    /// <summary>
    /// 특정 장소로 이동 (이름으로)
    /// </summary>
    public void GoToLocation(string locationName)
    {
        if (locationManager == null)
            return;

        int index = locationManager.locations.FindIndex(loc => loc.locationName == locationName);
        if (index >= 0)
        {
            OnLocationButtonClicked(index);
        }
        else
        {
            Debug.LogError($"LocationSelectionUI: Location '{locationName}' not found!");
        }
    }
}
