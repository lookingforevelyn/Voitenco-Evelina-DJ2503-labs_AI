using UnityEngine;

public class AyuAI : MonoBehaviour
{
    public static AyuAI Instance { get; private set; }

    public enum AyuState
    {
        WaitingForPlayer,
        IntroGreeting,
        FollowingPlayer,
        BaseWandering,
        PlayingWithDingus,
        LeadingToSecret,
        ReturningToBase
    }

    [Header("Ссылки на объекты")]
    [Tooltip("Игрок (если оставить пустым — возьмётся из DingusAI)")]
    public Transform playerTransform;
    [Tooltip("Тот же Empty-объект центра базы, что и у Дингуса")]
    public Transform homeCenter;
    [Tooltip("Тот же радиус базы, что и у Дингуса (при входе в него Айу станет жить на базе)")]
    public float homeRadius = 10f;

    [Header("1. Встреча и следование за игроком")]
    [Tooltip("На сколько метров Айу пройдёт вперёд после нажатия E")]
    public float introForwardDistance = 1.5f;
    [Tooltip("Дистанция, на которой Айу держится от игрока (3 метра)")]
    public float followDistance = 3f;

    [Header("2. Поведение на базе (как у Дингуса)")]
    public float wanderRadius = 4f;
    public float minStepDistance = 1.2f;
    public float maxTimeToReachTarget = 5f;
    public float playerDetectRadius = 5f;
    public float stopDistanceFromPlayer = 2f;
    public float minSitTime = 2.5f;
    public float maxSitTime = 5.5f;

    [Header("3. Игры с Дингусом")]
    [Tooltip("Радиус, в котором коты замечают друг друга и начинают играть")]
    public float catPlayDetectRadius = 3.5f;
    [Tooltip("Пауза (сек) после игры, прежде чем коты снова начнут играть")]
    public float catPlayCooldown = 35f;

    [Header("4. Сюжетный поход к секретному месту")]
    [Tooltip("Empty-объект на карте, куда Айу поведёт игрока и Дингуса")]
    public Transform secretDestination;
    [Tooltip("Фраза Дингуса, когда Айу начинает вести к цели")]
    [TextArea(2, 3)]
    public string dingusLeadPhrase = "Смотри! Айу хочет нас куда-то привести. Похоже, он учуял редкий кристалл — давай пойдём за ним!";
    [Tooltip("Если игрок отстанет дальше этого расстояния, Айу вернётся к нему и покрутится")]
    public float maxPlayerLagDistance = 9f;
    [Tooltip("Название кристалла в секретном месте (оставь пустым, чтобы сработал любой выкопанный кристалл)")]
    public string targetCrystalName = "";

    [Header("5. Условия для старта секретного похода")]
    [Tooltip("Объект стройки ракеты (найдётся сам, если оставить пустым)")]
    public RocketBuilder rocketBuilder;
    [Tooltip("Сколько типов материалов должно быть полностью сдано в ракету")]
    public int requiredRocketMaterials = 4;

    [Space(5)]
    [Tooltip("Менеджер улучшений (найдётся сам, если оставить пустым)")]
    public UpgradeManager upgradeManager;
    [Tooltip("Необязательно: можно вручную перетащить сюда Бур и Лопату вместо UpgradeManager")]
    public BaseDigTool[] playerTools;

    [Space(5)]
    [Tooltip("Инвентарь игрока (найдётся сам, если оставить пустым)")]
    public PlayerInventory playerInventory;
    [Tooltip("Перетащи сюда префаб баллончика с кислородом из папки Prefabs")]
    public CollectibleItem oxygenCanisterPrefab;
    [Tooltip("Точное название баллончика в инвентаре (используется, если не указан префаб выше)")]
    public string oxygenCanisterItemName = "Oxygen Canister";
    [Tooltip("Сколько баллончиков кислорода должно лежать в инвентаре")]
    public int requiredOxygenCanisters = 5;

    [Header("Настройка прыжков и модели")]
    public float moveSpeed = 2.6f;
    public float expeditionSpeed = 3.2f;
    public float hopHeight = 0.35f;
    public float hopDuration = 0.35f;
    public float pauseBetweenHops = 0.08f;
    public float rotationSpeed = 8f;
    [Tooltip("180 = развернуть модель мордой вперёд (если из Blender идёт задом)")]
    public float modelYawOffset = 180f;
    public float groundHeightOffset = 0f;

    [Header("Трюк с вращением (1–5 прыжков)")]
    [Range(0f, 1f)] public float spinTrickChance = 0.35f;
    public int minTrickJumps = 1;
    public int maxTrickJumps = 5;
    public float trickHopHeight = 0.6f;
    public float trickSingleHopDuration = 0.45f;

    [Header("Звук вращения")]
    public AudioSource audioSource;
    [Tooltip("Музыка или звук, который играет, пока Айу крутится")]
    public AudioClip spinMusic;
    [Range(0f, 1f)] public float spinMusicVolume = 0.7f;
    [Tooltip("Обрывать звук, когда вращение закончилось (выключи, если это короткий джингл)")]
    public bool stopMusicWhenSpinEnds = true;

    [Header("Текущее состояние (Отладка)")]
    [SerializeField] private AyuState currentState = AyuState.WaitingForPlayer;

    private float baseGroundY;
    private float currentVerticalOffset = 0f;
    private float hopTimer = 0f;
    private float stateTimer = 0f;
    private float targetMoveTimer = 0f;
    private float playerCooldownTimer = 0f;
    private float catPlayCooldownTimer = 0f;

    private Vector3 introTargetPos;
    private int introPhase = 0;

    private Vector3 currentTarget;
    private bool wasVisitingPlayer = false;

    private bool isDoingSpinTrick = false;
    private float trickStartYaw = 0f;
    private int totalTrickJumps = 1;
    private int currentTrickJump = 0;

    private Vector3 playCenter;
    private Vector3 playRightDir;
    private int playStep = 0;
    private float playStepTimer = 0f;

    private float conditionCheckTimer = 0f;
    private bool secretQuestStarted = false;
    private bool secretQuestCompleted = false;
    private bool callingPlayerBack = false;
    private bool arrivedAtSecretSpot = false;

    private DingusMovement dingusMovement;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (playerTransform == null && DingusAI.Instance != null)
            playerTransform = DingusAI.Instance.playerTransform;

        if (playerInventory == null)
        {
            if (playerTransform != null)
                playerInventory = playerTransform.GetComponent<PlayerInventory>();
            if (playerInventory == null)
                playerInventory = FindObjectOfType<PlayerInventory>();
        }

        if (rocketBuilder == null)
            rocketBuilder = FindObjectOfType<RocketBuilder>();

        if (upgradeManager == null)
            upgradeManager = FindObjectOfType<UpgradeManager>();

        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        dingusMovement = FindObjectOfType<DingusMovement>();

        if (homeCenter == null && dingusMovement != null)
            homeCenter = dingusMovement.homeCenter;

        baseGroundY = DetectFloorY(transform.position);
        currentState = AyuState.WaitingForPlayer;
    }

    private void Update()
    {
        if (playerCooldownTimer > 0f) playerCooldownTimer -= Time.deltaTime;
        if (catPlayCooldownTimer > 0f) catPlayCooldownTimer -= Time.deltaTime;

        switch (currentState)
        {
            case AyuState.WaitingForPlayer:
                currentVerticalOffset = 0f;
                break;

            case AyuState.IntroGreeting:
                UpdateIntroGreeting();
                break;

            case AyuState.FollowingPlayer:
                UpdateFollowingPlayer();
                break;

            case AyuState.BaseWandering:
                UpdateBaseWandering();
                break;

            case AyuState.PlayingWithDingus:
                UpdatePlayingWithDingus();
                break;

            case AyuState.LeadingToSecret:
                UpdateLeadingToSecret();
                break;

            case AyuState.ReturningToBase:
                UpdateReturningToBase();
                break;
        }

        Vector3 pos = transform.position;
        pos.y = baseGroundY + groundHeightOffset + currentVerticalOffset;
        transform.position = pos;
    }

    public bool CanInteractWithE()
    {
        return currentState == AyuState.WaitingForPlayer;
    }

    private void PlaySpinMusic()
    {
        if (audioSource == null || spinMusic == null) return;
        audioSource.clip = spinMusic;
        audioSource.volume = spinMusicVolume;
        audioSource.loop = false;
        audioSource.Play();
    }

    private void StopSpinMusic()
    {
        if (audioSource != null && stopMusicWhenSpinEnds && audioSource.isPlaying)
            audioSource.Stop();
    }

    public void InteractWithPlayer()
    {
        if (currentState != AyuState.WaitingForPlayer) return;

        Vector3 dir = playerTransform != null
            ? (playerTransform.position - transform.position)
            : (Quaternion.Euler(0f, -modelYawOffset, 0f) * transform.forward);
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;

        introTargetPos = transform.position + dir.normalized * introForwardDistance;
        introPhase = 0;
        hopTimer = 0f;
        currentState = AyuState.IntroGreeting;
    }

    private void UpdateIntroGreeting()
    {
        if (introPhase == 0)
        {
            if (HorizontalDistance(transform.position, introTargetPos) <= 0.2f)
            {
                introPhase = 1;
                StartSpinRoutine(Random.Range(2, 4));
            }
            else
            {
                PerformHopStep(introTargetPos, moveSpeed);
            }
        }
        else if (introPhase == 1)
        {
            if (playerTransform != null) RotateTowards(playerTransform.position);

            if (!UpdateSpinRoutine())
            {
                currentState = AyuState.FollowingPlayer;
                hopTimer = 0f;
            }
        }
    }


    private void UpdateFollowingPlayer()
    {
        if (playerTransform == null) return;

        if (homeCenter != null && HorizontalDistance(transform.position, homeCenter.position) <= homeRadius * 0.9f)
        {
            EnterBaseMode();
            return;
        }

        float distToPlayer = HorizontalDistance(transform.position, playerTransform.position);

        if (distToPlayer > followDistance)
        {
            PerformHopStep(playerTransform.position, expeditionSpeed);
        }
        else
        {
            currentVerticalOffset = 0f;
            hopTimer = 0f;
            RotateTowards(playerTransform.position);
        }
    }

    private void EnterBaseMode()
    {
        currentState = AyuState.BaseWandering;
        isDoingSpinTrick = false;
        currentVerticalOffset = 0f;
        stateTimer = 1.5f;
        conditionCheckTimer = 0f;
    }


    private void UpdateBaseWandering()
    {
        if (!secretQuestStarted && !secretQuestCompleted && secretDestination != null)
        {
            conditionCheckTimer -= Time.deltaTime;
            if (conditionCheckTimer <= 0f)
            {
                conditionCheckTimer = 0.5f;
                if (AreSecretQuestConditionsMet())
                {
                    StartSecretQuest();
                    return;
                }
            }
        }

        if (catPlayCooldownTimer <= 0f && dingusMovement != null && !dingusMovement.IsBusyInQuestOrPlay())
        {
            float distToDingus = HorizontalDistance(transform.position, dingusMovement.transform.position);
            if (distToDingus <= catPlayDetectRadius)
            {
                InitiatePlayWithDingus();
                return;
            }
        }

        if (isDoingSpinTrick)
        {
            if (!UpdateSpinRoutine())
            {
                isDoingSpinTrick = false;
                stateTimer = Random.Range(minSitTime, maxSitTime);
            }
            return;
        }

        if (playerTransform != null && playerCooldownTimer <= 0f && !wasVisitingPlayer)
        {
            float distToPlayer = HorizontalDistance(transform.position, playerTransform.position);
            float playerFromHome = homeCenter != null ? HorizontalDistance(homeCenter.position, playerTransform.position) : 0f;

            if (distToPlayer <= playerDetectRadius && playerFromHome <= homeRadius + stopDistanceFromPlayer)
            {
                wasVisitingPlayer = true;
                currentTarget = playerTransform.position;
                targetMoveTimer = 0f;
            }
        }

        if (stateTimer > 0f)
        {
            if (wasVisitingPlayer && playerTransform != null)
                RotateTowards(playerTransform.position);

            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                wasVisitingPlayer = false;
                PickNewWanderTarget();
            }
            return;
        }

        targetMoveTimer += Time.deltaTime;
        Vector3 activeGoal = (wasVisitingPlayer && playerTransform != null) ? playerTransform.position : currentTarget;
        float stopDist = wasVisitingPlayer ? stopDistanceFromPlayer : 0.2f;

        if (targetMoveTimer >= maxTimeToReachTarget || IsObstacleAhead(activeGoal))
        {
            wasVisitingPlayer = false;
            PickNewWanderTarget();
            return;
        }

        if (HorizontalDistance(transform.position, activeGoal) <= stopDist)
        {
            currentVerticalOffset = 0f;
            hopTimer = 0f;
            if (wasVisitingPlayer) playerCooldownTimer = 18f;

            if (Random.value <= spinTrickChance)
            {
                isDoingSpinTrick = true;
                StartSpinRoutine(Random.Range(minTrickJumps, maxTrickJumps + 1));
            }
            else
            {
                stateTimer = Random.Range(minSitTime, maxSitTime);
            }
            return;
        }

        PerformHopStep(activeGoal, moveSpeed);
    }

    public bool AreSecretQuestConditionsMet()
    {
        if (rocketBuilder == null || rocketBuilder.requirements == null)
            return false;

        int completedMaterials = 0;
        foreach (var req in rocketBuilder.requirements)
        {
            if (req != null && req.requiredAmount > 0 && req.currentAmount >= req.requiredAmount)
            {
                completedMaterials++;
            }
        }

        if (completedMaterials < requiredRocketMaterials)
            return false;

        BaseDigTool[] tools = (playerTools != null && playerTools.Length > 0)
            ? playerTools
            : (upgradeManager != null ? upgradeManager.toolsToUpgrade : null);

        if (tools == null || tools.Length == 0)
            return false;

        bool hasAnyTool = false;
        foreach (var tool in tools)
        {
            if (tool == null) continue;
            hasAnyTool = true;
            if (!tool.IsMaxLevel())
                return false;
        }

        if (!hasAnyTool)
            return false;

        if (playerInventory == null)
            return false;

        string canisterName = oxygenCanisterPrefab != null
            ? oxygenCanisterPrefab.itemName
            : oxygenCanisterItemName;

        if (string.IsNullOrEmpty(canisterName))
            return false;

        if (playerInventory.GetItemAmount(canisterName) < requiredOxygenCanisters)
            return false;

        return true;
    }


    private void InitiatePlayWithDingus()
    {
        Vector3 mid = (transform.position + dingusMovement.transform.position) * 0.5f;
        Vector3 between = (dingusMovement.transform.position - transform.position);
        between.y = 0f;
        if (between.sqrMagnitude < 0.01f) between = Vector3.forward;

        Vector3 rightDir = Vector3.Cross(Vector3.up, between.normalized);

        StartPlaySession(mid, rightDir);
        dingusMovement.StartPlayWithAyu(mid, rightDir);
    }

    public void StartPlaySession(Vector3 center, Vector3 rightDir)
    {
        currentState = AyuState.PlayingWithDingus;
        playCenter = center;
        playRightDir = rightDir;
        playStep = 0;
        playStepTimer = 0f;
        hopTimer = 0f;
        isDoingSpinTrick = false;
    }

    private void UpdatePlayingWithDingus()
    {
        if (dingusMovement == null)
        {
            FinishCatPlay();
            return;
        }

        if (playStep == 0)
        {
            Vector3 mySpot = playCenter - playRightDir * 0.65f;
            if (HorizontalDistance(transform.position, mySpot) <= 0.25f || playStepTimer > 2.5f)
            {
                playStep = 1;
                playStepTimer = 0f;
                StartSpinRoutine(2);
            }
            else
            {
                playStepTimer += Time.deltaTime;
                PerformHopStep(mySpot, moveSpeed);
            }
        }
        else if (playStep == 1)
        {
            if (!UpdateSpinRoutine())
            {
                playStep = 2;
                playStepTimer = 0f;
            }
        }
        else if (playStep == 2)
        {
            playStepTimer += Time.deltaTime;
            Vector3 leftSpot = playCenter - playRightDir * 1.8f;
            PerformHopStep(leftSpot, moveSpeed * 1.15f);

            if (playStepTimer >= 1.3f)
            {
                playStep = 3;
                playStepTimer = 0f;
            }
        }
        else if (playStep == 3)
        {
            playStepTimer += Time.deltaTime;
            Vector3 rightSpot = playCenter + playRightDir * 1.4f;
            PerformHopStep(rightSpot, moveSpeed * 1.15f);

            if (playStepTimer >= 1.5f)
            {
                playStep = 4;
                StartSpinRoutine(1);
            }
        }
        else if (playStep == 4)
        {
            if (!UpdateSpinRoutine())
            {
                FinishCatPlay();
            }
        }
    }

    private void FinishCatPlay()
    {
        catPlayCooldownTimer = catPlayCooldown;
        currentVerticalOffset = 0f;
        currentState = AyuState.BaseWandering;
        PickNewWanderTarget();
    }


    public void StartSecretQuest()
    {
        if (secretQuestStarted || secretDestination == null) return;
        if (!AreSecretQuestConditionsMet()) return;

        secretQuestStarted = true;
        arrivedAtSecretSpot = false;
        callingPlayerBack = false;
        isDoingSpinTrick = false;
        hopTimer = 0f;
        currentState = AyuState.LeadingToSecret;

        if (DingusAI.Instance != null)
        {
            DingusAI.Instance.TriggerAyuLeadDialogue(dingusLeadPhrase);
        }

        if (dingusMovement != null)
        {
            dingusMovement.StartExpedition(transform, secretDestination);
        }
    }

    private void UpdateLeadingToSecret()
    {
        if (secretDestination == null) return;

        if (arrivedAtSecretSpot)
        {
            if (isDoingSpinTrick)
            {
                if (!UpdateSpinRoutine()) isDoingSpinTrick = false;
            }
            else
            {
                currentVerticalOffset = 0f;
                if (playerTransform != null) RotateTowards(playerTransform.position);

                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    stateTimer = 5f;
                    isDoingSpinTrick = true;
                    StartSpinRoutine(1);
                }
            }
            return;
        }

        if (playerTransform != null)
        {
            float distToPlayer = HorizontalDistance(transform.position, playerTransform.position);

            if (!callingPlayerBack && distToPlayer > maxPlayerLagDistance)
            {
                callingPlayerBack = true;
                isDoingSpinTrick = false;
            }

            if (callingPlayerBack)
            {
                if (isDoingSpinTrick)
                {
                    if (!UpdateSpinRoutine())
                    {
                        isDoingSpinTrick = false;
                        callingPlayerBack = false;
                    }
                    return;
                }

                if (distToPlayer > 3.2f)
                {
                    PerformHopStep(playerTransform.position, expeditionSpeed);
                }
                else
                {
                    currentVerticalOffset = 0f;
                    isDoingSpinTrick = true;
                    StartSpinRoutine(2);
                }
                return;
            }
        }

        float distToSecret = HorizontalDistance(transform.position, secretDestination.position);
        if (distToSecret <= 2.2f)
        {
            arrivedAtSecretSpot = true;
            currentVerticalOffset = 0f;
            stateTimer = 1f;
            isDoingSpinTrick = true;
            StartSpinRoutine(2);
        }
        else
        {
            PerformHopStep(secretDestination.position, expeditionSpeed);
        }
    }

    public void OnCrystalCollected(string collectedItemName)
    {
        if (!secretQuestStarted || secretQuestCompleted) return;
        if (currentState != AyuState.LeadingToSecret) return;

        bool nearSecret = secretDestination != null &&
                          playerTransform != null &&
                          HorizontalDistance(playerTransform.position, secretDestination.position) <= 12f;

        bool nameMatches = string.IsNullOrEmpty(targetCrystalName) || collectedItemName == targetCrystalName;

        if (nearSecret && nameMatches)
        {
            secretQuestCompleted = true;
            isDoingSpinTrick = false;
            hopTimer = 0f;
            currentState = AyuState.ReturningToBase;

            if (dingusMovement != null)
            {
                dingusMovement.ReturnToBase();
            }
        }
    }

    private void UpdateReturningToBase()
    {
        if (homeCenter == null)
        {
            EnterBaseMode();
            return;
        }

        float distToHome = HorizontalDistance(transform.position, homeCenter.position);
        if (distToHome <= homeRadius * 0.75f)
        {
            EnterBaseMode();
        }
        else
        {
            PerformHopStep(homeCenter.position, expeditionSpeed);
        }
    }


    private void StartSpinRoutine(int jumpsCount)
    {
        currentTrickJump = 0;
        totalTrickJumps = Mathf.Max(1, jumpsCount);
        stateTimer = 0f;
        trickStartYaw = transform.eulerAngles.y;
        PlaySpinMusic();
    }

    private bool UpdateSpinRoutine()
    {
        float singleDur = Mathf.Max(0.1f, trickSingleHopDuration);
        stateTimer += Time.deltaTime;
        float t = Mathf.Clamp01(stateTimer / singleDur);

        currentVerticalOffset = 4f * trickHopHeight * t * (1f - t);

        float completedAngle = currentTrickJump * 360f;
        float currentAngle = Mathf.SmoothStep(0f, 360f, t);

        Vector3 euler = transform.eulerAngles;
        euler.y = trickStartYaw + completedAngle + currentAngle;
        transform.eulerAngles = euler;

        if (t >= 1f)
        {
            currentTrickJump++;
            stateTimer = 0f;
            if (currentTrickJump >= totalTrickJumps)
            {
                currentVerticalOffset = 0f;
                StopSpinMusic();
                return false;
            }
        }

        return true;
    }

    private void PerformHopStep(Vector3 targetPos, float speed)
    {
        RotateTowards(targetPos);

        float totalCycle = Mathf.Max(0.05f, hopDuration) + Mathf.Max(0f, pauseBetweenHops);
        hopTimer += Time.deltaTime;

        if (hopTimer <= hopDuration)
        {
            float t = hopTimer / hopDuration;
            currentVerticalOffset = 4f * hopHeight * t * (1f - t);

            Vector3 flatCurrent = new Vector3(transform.position.x, 0f, transform.position.z);
            Vector3 flatTarget = new Vector3(targetPos.x, 0f, targetPos.z);
            Vector3 nextFlat = Vector3.MoveTowards(flatCurrent, flatTarget, speed * Time.deltaTime);

            transform.position = new Vector3(nextFlat.x, transform.position.y, nextFlat.z);
            baseGroundY = DetectFloorY(transform.position);
        }
        else
        {
            currentVerticalOffset = 0f;
            if (hopTimer >= totalCycle) hopTimer = 0f;
        }
    }

    private void PickNewWanderTarget()
    {
        Vector3 bestPoint = homeCenter != null ? homeCenter.position : transform.position;

        for (int i = 0; i < 20; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minStepDistance, wanderRadius);
            Vector3 candidate = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

            if (homeCenter != null)
            {
                Vector3 offsetFromHome = candidate - homeCenter.position;
                offsetFromHome.y = 0f;
                if (offsetFromHome.magnitude > homeRadius)
                {
                    candidate = homeCenter.position + offsetFromHome.normalized * Random.Range(0.5f, homeRadius * 0.85f);
                }
            }

            if (HorizontalDistance(transform.position, candidate) >= minStepDistance * 0.7f && !IsObstacleAhead(candidate))
            {
                bestPoint = candidate;
                break;
            }
        }

        currentTarget = bestPoint;
        hopTimer = 0f;
        targetMoveTimer = 0f;
    }

    private void RotateTowards(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, modelYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    private float DetectFloorY(Vector3 pos)
    {
        Vector3 rayOrigin = new Vector3(pos.x, pos.y + 4f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 12f);

        float highestFloor = baseGroundY;
        bool found = false;

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

            if (!found || hit.point.y > highestFloor)
            {
                highestFloor = hit.point.y;
                found = true;
            }
        }

        return found ? highestFloor : pos.y;
    }

    private bool IsObstacleAhead(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return false;

        Vector3 origin = transform.position + Vector3.up * 0.4f;
        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.25f, dir.normalized, 0.8f);

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (playerTransform != null && (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform))) continue;
            if (dingusMovement != null && (hit.transform == dingusMovement.transform || hit.transform.IsChildOf(dingusMovement.transform))) continue;

            return true;
        }
        return false;
    }

    private float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, followDistance);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);

        if (secretDestination != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, secretDestination.position);
            Gizmos.DrawWireSphere(secretDestination.position, 2f);
        }
    }
}