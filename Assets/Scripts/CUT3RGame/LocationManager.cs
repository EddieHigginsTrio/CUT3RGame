using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// 펫이 방문할 수 있는 장소 정의
/// 각 장소는 독립적인 Data Folder를 가짐
/// </summary>
[System.Serializable]
public class PetLocation
{
    [Header("Location Info")]
    public string locationName;      // "공원", "카페", "집" 등
    public Sprite locationIcon;      // 장소 아이콘 (UI용)

    [TextArea(2, 4)]
    public string description;       // 장소 설명

    [Header("Data Folder")]
    [Tooltip("StreamingAssets 내의 데이터 폴더 이름")]
    public string dataFolderName;    // 예: "park", "cafe", "home"

    [Header("Frame Sequences")]
    [Tooltip("이 장소에서 사용 가능한 프레임 시퀀스들")]
    public List<FrameSequence> frameSequences = new List<FrameSequence>();

    [Header("Rewards")]
    [Tooltip("이 장소를 완료하면 얻는 행복도")]
    public int happinessReward = 10;

    [Tooltip("이 장소를 완료하면 얻는 경험치")]
    public int experienceReward = 5;

    [Header("Unlock Conditions")]
    [Tooltip("이 장소를 해금하기 위해 필요한 레벨")]
    public int requiredLevel = 0;

    [HideInInspector]
    public int totalFrames = 0;  // 이 장소의 전체 프레임 개수
}

/// <summary>
/// 하나의 활동 시퀀스 (프레임 범위)
/// </summary>
[System.Serializable]
public class FrameSequence
{
    public string sequenceName;  // "산책", "놀이", "휴식" 등
    public int startFrame;
    public int endFrame;

    public int FrameCount => endFrame - startFrame + 1;
}

/// <summary>
/// 펫 키우기 게임의 Location 관리 시스템
/// - 여러 Data Folder(Location)를 관리
/// - 각 Location마다 랜덤 프레임 시퀀스 재생
/// - FrameBasedPointCloudLoader는 배경 렌더링만 담당
/// </summary>
public class LocationManager : MonoBehaviour
{
    [Header("References")]
    public FrameBasedPointCloudLoader pointCloudLoader;

    [Header("Locations")]
    [Tooltip("메인 화면 Location")]
    public PetLocation mainLocation;

    [Tooltip("방문 가능한 모든 장소들")]
    public List<PetLocation> locations = new List<PetLocation>();

    [Header("Current State")]
    [Tooltip("현재 상태: true=메인화면, false=장소 활동중")]
    public bool isInMainLocation = true;

    [Tooltip("현재 활동중인 장소 인덱스 (-1 = 메인화면)")]
    public int currentLocationIndex = -1;

    [Tooltip("현재 재생중인 시퀀스")]
    public FrameSequence currentSequence = null;

    [Tooltip("잠금 해제된 장소들")]
    public List<int> unlockedLocations = new List<int>();

    [Header("Playback Settings")]
    [Tooltip("각 장소의 프레임 재생 속도")]
    public float playbackSpeed = 1.0f;

    [Tooltip("마지막 프레임 도달 시 자동으로 결과 표시")]
    public bool autoShowResultOnEnd = true;

    [Header("Sequence Selection")]
    [Tooltip("시퀀스 선택 방식: Random or Sequential")]
    public SequenceSelectionMode selectionMode = SequenceSelectionMode.Random;

    [Header("Debug")]

    // Events
    public System.Action OnEnteredMainLocation;              // 메인 화면 진입
    public System.Action<PetLocation> OnEnteredLocation;     // 장소 진입
    public System.Action<PetLocation> OnLocationCompleted;   // 장소 완료 (프레임 끝)
    public System.Action<PetLocation> OnLocationUnlocked;    // 장소 해금

    // Private
    private bool isPlayingLocation = false;
    private bool hasReachedEnd = false;
    private int currentSequenceIndex = 0;
    private float frameTimer = 0f;  // 프레임 재생 타이머

    public enum SequenceSelectionMode
    {
        Random,      // 랜덤 선택
        Sequential   // 순차 선택
    }

    void Start()
    {
        // Find PointCloudLoader if not assigned
        if (pointCloudLoader == null)
        {
            pointCloudLoader = FindObjectOfType<FrameBasedPointCloudLoader>();
        }

        if (pointCloudLoader == null)
        {
            return;
        }

        // 첫 장소 자동 해금
        if (locations.Count > 0 && unlockedLocations.Count == 0)
        {
            UnlockLocation(0);
        }

        // 메인 화면으로 시작
        EnterMainLocation();
    }

    void Update()
    {
        // 장소 활동중일 때만 체크
        if (!isInMainLocation && isPlayingLocation)
        {
            // 프레임 자동 재생 (startFrame부터 endFrame까지)
            AdvanceFrame();

            // 진행 상황 체크
            CheckLocationProgress();
        }
    }

    /// <summary>
    /// 프레임 자동 재생 (시퀀스 범위 내에서만)
    /// </summary>
    void AdvanceFrame()
    {
        if (pointCloudLoader == null || currentSequence == null)
            return;

        // 이미 endFrame에 도달했으면 재생 중지
        if (hasReachedEnd)
            return;

        // 타이머 업데이트
        frameTimer += Time.deltaTime;

        // playbackSpeed에 따라 프레임 진행
        float frameInterval = 1.0f / playbackSpeed;

        if (frameTimer >= frameInterval)
        {
            frameTimer = 0f;

            int currentFrame = pointCloudLoader.currentFrame;

            // endFrame에 도달하지 않았으면 다음 프레임으로
            if (currentFrame < currentSequence.endFrame)
            {
                pointCloudLoader.currentFrame = currentFrame + 1;
                pointCloudLoader.UpdateVisualization();
            }
        }
    }

    /// <summary>
    /// 장소 진행 상황 체크 (마지막 프레임 도달 여부)
    /// </summary>
    void CheckLocationProgress()
    {
        if (pointCloudLoader == null || currentSequence == null)
            return;

        int currentFrame = pointCloudLoader.currentFrame;

        // 마지막 프레임 도달
        if (currentFrame >= currentSequence.endFrame && !hasReachedEnd)
        {
            hasReachedEnd = true;

            PetLocation currentLoc = GetCurrentLocation();

            // 자동 재생 정지
            if (pointCloudLoader != null)
            {
                pointCloudLoader.autoPlay = false;

                // PointCloud 렌더링 정리 (프레임 저하 방지)
                ClearPointCloudData();
            }

            // 결과 표시
            if (autoShowResultOnEnd)
            {
                ShowLocationResult(currentLoc);
            }
        }
    }

    /// <summary>
    /// PointCloud 데이터 및 렌더링 정리
    /// </summary>
    void ClearPointCloudData()
    {
        if (pointCloudLoader == null)
            return;

        // 렌더링된 GameObject들 제거
        StartCoroutine(ClearPointCloudDataCoroutine());
    }

    /// <summary>
    /// PointCloud 정리 코루틴 (1프레임 대기 후 정리)
    /// </summary>
    IEnumerator ClearPointCloudDataCoroutine()
    {
        // 1프레임 대기 (마지막 프레임이 표시되도록)
        yield return null;

        if (pointCloudLoader != null)
        {
            // 씬에서 렌더링된 모든 PointCloud GameObject 제거
            foreach (Transform child in pointCloudLoader.transform)
            {
                Destroy(child.gameObject);
            }

            // 프레임 데이터 메모리 해제
            pointCloudLoader.frames.Clear();
            pointCloudLoader.totalFrames = 0;

            Debug.Log("[LocationManager] PointCloud 데이터 정리 완료");
        }
    }

    /// <summary>
    /// 메인 화면으로 진입
    /// </summary>
    public void EnterMainLocation()
    {
        isInMainLocation = true;
        currentLocationIndex = -1;
        currentSequence = null;
        isPlayingLocation = false;
        hasReachedEnd = false;

        // 메인 화면 데이터 폴더 로드
        if (mainLocation != null && pointCloudLoader != null)
        {
            LoadLocationDataFolder(mainLocation);
            pointCloudLoader.autoPlay = false; // 메인에서는 정지
        }

        // 이벤트 발생
        OnEnteredMainLocation?.Invoke();
    }

    /// <summary>
    /// 특정 장소로 이동 (랜덤 또는 순차 시퀀스 선택)
    /// </summary>
    public void EnterLocation(int locationIndex)
    {
        if (locationIndex < 0 || locationIndex >= locations.Count)
        {
            return;
        }

        if (!IsLocationUnlocked(locationIndex))
        {
            return;
        }

        PetLocation location = locations[locationIndex];

        isInMainLocation = false;
        currentLocationIndex = locationIndex;
        isPlayingLocation = true;
        hasReachedEnd = false;

        // 시퀀스 선택
        SelectSequence(location);

        // 장소 데이터 폴더 로드
        LoadLocationDataFolder(location);

        // 선택된 시퀀스 재생 시작
        if (pointCloudLoader != null && currentSequence != null)
        {
            // 4D 모드 활성화 (현재 프레임만 렌더링)
            pointCloudLoader.show4D = true;

            pointCloudLoader.currentFrame = currentSequence.startFrame;
            pointCloudLoader.autoPlay = false;  // LocationManager가 직접 프레임 제어
            pointCloudLoader.UpdateVisualization();  // 시작 프레임 표시
        }

        // 프레임 타이머 초기화
        frameTimer = 0f;

        // 이벤트 발생
        OnEnteredLocation?.Invoke(location);
    }

    /// <summary>
    /// 장소 이름으로 입장
    /// </summary>
    public void EnterLocation(string locationName)
    {
        int index = locations.FindIndex(loc => loc.locationName == locationName);
        if (index >= 0)
        {
            EnterLocation(index);
        }
    }

    /// <summary>
    /// 시퀀스 선택 (랜덤 또는 순차)
    /// </summary>
    void SelectSequence(PetLocation location)
    {
        if (location.frameSequences == null || location.frameSequences.Count == 0)
        {
            return;
        }

        if (selectionMode == SequenceSelectionMode.Random)
        {
            // 랜덤 선택
            int randomIndex = Random.Range(0, location.frameSequences.Count);
            currentSequence = location.frameSequences[randomIndex];
        }
        else
        {
            // 순차 선택
            currentSequenceIndex = currentSequenceIndex % location.frameSequences.Count;
            currentSequence = location.frameSequences[currentSequenceIndex];
            currentSequenceIndex++;
        }
    }

    /// <summary>
    /// 장소의 Data Folder 로드
    /// </summary>
    void LoadLocationDataFolder(PetLocation location)
    {
        if (pointCloudLoader == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(location.dataFolderName))
        {
            return;
        }

        // FrameBasedPointCloudLoader의 dataFolder 변경
        pointCloudLoader.dataFolder = location.dataFolderName;

        // 데이터 다시 로드
        StartCoroutine(ReloadPointCloudData());
    }

    /// <summary>
    /// Point Cloud 데이터 재로드 코루틴
    /// </summary>
    IEnumerator ReloadPointCloudData()
    {
        // 기존 데이터 클리어
        pointCloudLoader.frames.Clear();
        pointCloudLoader.totalFrames = 0;

        // 새 데이터 로드
        // TODO: 향후 최적화 - 시퀀스 범위만 로드하는 LoadFrameRange() 구현
        if (pointCloudLoader.asyncLoading)
        {
            yield return StartCoroutine(pointCloudLoader.LoadAllFramesAsync());
        }
        else
        {
            pointCloudLoader.LoadAllFrames();
        }

        // 현재 장소의 totalFrames 업데이트
        if (!isInMainLocation && currentLocationIndex >= 0)
        {
            locations[currentLocationIndex].totalFrames = pointCloudLoader.totalFrames;
        }
        else if (mainLocation != null)
        {
            mainLocation.totalFrames = pointCloudLoader.totalFrames;
        }
    }

    /// <summary>
    /// 장소 완료 결과 표시
    /// </summary>
    void ShowLocationResult(PetLocation location)
    {
        // 이벤트 발생 (UI에서 결과창 표시)
        OnLocationCompleted?.Invoke(location);
    }

    /// <summary>
    /// 결과 확인 후 메인으로 복귀
    /// </summary>
    public void ReturnToMain()
    {
        EnterMainLocation();
    }

    /// <summary>
    /// 장소 해금
    /// </summary>
    public void UnlockLocation(int locationIndex)
    {
        if (locationIndex < 0 || locationIndex >= locations.Count)
        {
            return;
        }

        if (!unlockedLocations.Contains(locationIndex))
        {
            unlockedLocations.Add(locationIndex);

            OnLocationUnlocked?.Invoke(locations[locationIndex]);
        }
    }

    /// <summary>
    /// 장소가 해금되었는지 확인
    /// </summary>
    public bool IsLocationUnlocked(int locationIndex)
    {
        return unlockedLocations.Contains(locationIndex);
    }

    /// <summary>
    /// 레벨에 따라 장소 해금
    /// </summary>
    public void UnlockLocationsByLevel(int playerLevel)
    {
        for (int i = 0; i < locations.Count; i++)
        {
            if (locations[i].requiredLevel <= playerLevel)
            {
                UnlockLocation(i);
            }
        }
    }

    /// <summary>
    /// 현재 장소 가져오기
    /// </summary>
    public PetLocation GetCurrentLocation()
    {
        if (isInMainLocation)
            return mainLocation;

        if (currentLocationIndex >= 0 && currentLocationIndex < locations.Count)
            return locations[currentLocationIndex];

        return null;
    }

    /// <summary>
    /// 해금된 모든 장소 가져오기
    /// </summary>
    public List<PetLocation> GetUnlockedLocations()
    {
        List<PetLocation> unlocked = new List<PetLocation>();
        foreach (int index in unlockedLocations)
        {
            if (index >= 0 && index < locations.Count)
            {
                unlocked.Add(locations[index]);
            }
        }
        return unlocked;
    }

    /// <summary>
    /// 모든 장소 해금 (디버그용)
    /// </summary>
    [ContextMenu("Unlock All Locations")]
    public void UnlockAllLocations()
    {
        unlockedLocations.Clear();
        for (int i = 0; i < locations.Count; i++)
        {
            UnlockLocation(i);
        }
    }

    /// <summary>
    /// StreamingAssets에서 Data Folder들을 스캔하여 Location 자동 생성
    /// </summary>
    [ContextMenu("Scan And Generate Locations From Data Folders")]
    public void ScanAndGenerateLocations()
    {
        string streamingAssetsPath = Application.streamingAssetsPath;

        if (!Directory.Exists(streamingAssetsPath))
        {
            return;
        }

        locations.Clear();

        // 모든 서브디렉토리 스캔
        string[] subdirectories = Directory.GetDirectories(streamingAssetsPath);

        foreach (string dir in subdirectories)
        {
            string folderName = Path.GetFileName(dir);
            string depthPath = Path.Combine(dir, "depth");

            // depth 폴더가 있으면 유효한 데이터 폴더로 간주
            if (Directory.Exists(depthPath))
            {
                PetLocation newLocation = CreateLocationFromDataFolder(folderName);
                if (newLocation != null)
                {
                    locations.Add(newLocation);
                }
            }
        }

        // 첫 번째 장소를 메인으로 설정
        if (locations.Count > 0)
        {
            mainLocation = locations[0];
            locations.RemoveAt(0);
        }

        // 첫 장소 해금
        if (locations.Count > 0)
        {
            unlockedLocations.Clear();
            UnlockLocation(0);
        }
    }

    /// <summary>
    /// Data Folder로부터 Location 생성
    /// </summary>
    PetLocation CreateLocationFromDataFolder(string folderName)
    {
        string folderPath = Path.Combine(Application.streamingAssetsPath, folderName);
        string depthPath = Path.Combine(folderPath, "depth");

        if (!Directory.Exists(depthPath))
            return null;

        // depth 폴더에서 프레임 개수 확인
        string[] depthFiles = Directory.GetFiles(depthPath, "*.npy");
        int totalFrames = depthFiles.Length;

        if (totalFrames == 0)
        {
            return null;
        }

        PetLocation location = new PetLocation
        {
            locationName = FormatLocationName(folderName),
            dataFolderName = folderName,
            description = $"{FormatLocationName(folderName)}에서 시간 보내기",
            totalFrames = totalFrames,
            happinessReward = 10,
            experienceReward = 5,
            requiredLevel = locations.Count, // 순서대로 레벨 증가
            frameSequences = new List<FrameSequence>()
        };

        // 프레임 시퀀스 자동 생성 (전체를 여러 조각으로 분할)
        GenerateFrameSequences(location, totalFrames);

        return location;
    }

    /// <summary>
    /// 프레임 시퀀스 자동 생성
    /// </summary>
    void GenerateFrameSequences(PetLocation location, int totalFrames)
    {
        // 프레임을 여러 시퀀스로 분할
        int framesPerSequence = 10; // 각 시퀀스당 프레임 수

        string[] sequenceNames = {
            "활동 A", "활동 B", "활동 C", "활동 D",
            "활동 E", "활동 F", "활동 G", "활동 H"
        };

        int sequenceIndex = 0;
        for (int i = 0; i < totalFrames; i += framesPerSequence)
        {
            string seqName = sequenceIndex < sequenceNames.Length
                ? sequenceNames[sequenceIndex]
                : $"활동 {sequenceIndex}";

            FrameSequence sequence = new FrameSequence
            {
                sequenceName = seqName,
                startFrame = i,
                endFrame = Mathf.Min(i + framesPerSequence - 1, totalFrames - 1)
            };

            location.frameSequences.Add(sequence);
            sequenceIndex++;
        }
    }

    /// <summary>
    /// 폴더 이름을 읽기 좋은 형태로 변환
    /// </summary>
    string FormatLocationName(string folderName)
    {
        // 예: "park_01" → "Park 01"
        // 예: "cafe" → "Cafe"
        string formatted = folderName.Replace("_", " ");
        if (formatted.Length > 0)
        {
            formatted = char.ToUpper(formatted[0]) + formatted.Substring(1);
        }
        return formatted;
    }

    /// <summary>
    /// 에디터에서 기즈모 그리기
    /// </summary>
    void OnDrawGizmos()
    {
        if (locations == null || locations.Count == 0)
            return;

        // 메인 장소 표시
        if (mainLocation != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Vector3.zero, 1f);
        }

        // 각 장소 표시
        for (int i = 0; i < locations.Count; i++)
        {
            PetLocation location = locations[i];

            // 색상: 해금됨=초록, 잠김=회색, 현재=파랑
            Color gizmoColor = Color.gray;
            if (IsLocationUnlocked(i))
            {
                gizmoColor = Color.green;
            }
            if (i == currentLocationIndex)
            {
                gizmoColor = Color.blue;
            }

            Gizmos.color = gizmoColor;
            Vector3 position = new Vector3(i * 2f, 0, 0);
            Gizmos.DrawWireSphere(position, 0.5f);
        }
    }
}
