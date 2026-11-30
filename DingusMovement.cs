using UnityEngine;

public class DingusMovement : MonoBehaviour
{
    private enum MoveState
    {
        Wandering,
        ApproachingPlayer,
        Sitting,
        SpinTrick,
        PlayingWithAyu,
        ExpeditionFollow,
        ReturningToBase
    }

    [Header("Граница зоны (Empty-объект на базе)")]
    public Transform homeCenter;
    public float homeRadius = 10f;

    [Header("Радиус выбора точек и анти-застревание")]
    public float wanderRadius = 4f;
    public float minStepDistance = 1.2f;
    public float maxTimeToReachTarget = 5f;

    [Header("Реакция на игрока")]
    public Transform playerTransform;
    public float playerDetectRadius = 5f;
    public float stopDistanceFromPlayer = 2.0f;
    public float playerRevisitCooldown = 18f;

    [Header("Настройка прыжков (Инспектор)")]
    public float moveSpeed = 2.5f;
    public float hopHeight = 0.35f;
    public float hopDuration = 0.35f;
    public float pauseBetweenHops = 0.08f;

    [Header("Поворот и коррекция модели")]
    public float rotationSpeed = 8f;
    public float modelYawOffset = 180f;

    [Header("Отдых (сидение на месте)")]
    public float minSitTime = 2.5f;
    public float maxSitTime = 5.5f;

    [Header("Фишка: Прыжки с вращением на месте (1–5 раз)")]
    [Range(0f, 1f)] public float spinTrickChance = 0.35f;
    public int minTrickJumps = 1;
    public int maxTrickJumps = 5;
    public float trickHopHeight = 0.6f;
    public float trickSingleHopDuration = 0.45f;
    public float spinsPerTrickJump = 1f;

    [Header("Физика пола и препятствий")]
    public float obstacleCheckDistance = 0.8f;
    public float groundHeightOffset = 0f;

    [Header("Отладка (Только просмотр)")]
    [SerializeField] private MoveState currentState = MoveState.Sitting;

    private Vector3 currentTarget;
    private float baseGroundY;
    private float currentVerticalOffset = 0f;

    private float hopTimer = 0f;
    private float stateTimer = 0f;
    private float targetMoveTimer = 0f;
    private float playerCooldownTimer = 0f;
    private bool wasVisitingPlayer = false;

    private float trickStartYaw = 0f;
    private int totalTrickJumps = 1;
    private int currentTrickJump = 0;

    private Vector3 playCenter;
    private Vector3 playRightDir;
    private int playStep = 0;
    private float playStepTimer = 0f;

    private Transform expeditionLeader;
    private Transform expeditionGoal;

    private void Start()
    {
        if (playerTransform == null && DingusAI.Instance != null)
            playerTransform = DingusAI.Instance.playerTransform;

        if (homeCenter == null)
        {
            GameObject fallbackHome = new GameObject("DingusHomeCenter_Auto");
            fallbackHome.transform.position = transform.position;
            homeCenter = fallbackHome.transform;
        }

        baseGroundY = DetectFloorY(transform.position);
        EnterSittingState(initialSit: true);
    }

    private void Update()
    {
        if (playerCooldownTimer > 0f)
            playerCooldownTimer -= Time.deltaTime;

        if (CanNoticePlayer())
        {
            if (currentState != MoveState.ApproachingPlayer && !wasVisitingPlayer)
            {
                StartApproachingPlayer();
            }
        }

        switch (currentState)
        {
            case MoveState.Wandering:
                UpdateWandering();
                break;

            case MoveState.ApproachingPlayer:
                UpdateApproachingPlayer();
                break;

            case MoveState.Sitting:
                UpdateSitting();
                break;

            case MoveState.SpinTrick:
                UpdateSpinTrick();
                break;

            case MoveState.PlayingWithAyu:
                UpdatePlayingWithAyu();
                break;

            case MoveState.ExpeditionFollow:
                UpdateExpeditionFollow();
                break;

            case MoveState.ReturningToBase:
                UpdateReturningToBase();
                break;
        }

        Vector3 pos = transform.position;
        pos.y = baseGroundY + groundHeightOffset + currentVerticalOffset;
        transform.position = pos;
    }

    public bool IsBusyInQuestOrPlay()
    {
        return currentState == MoveState.PlayingWithAyu ||
               currentState == MoveState.ExpeditionFollow ||
               currentState == MoveState.ReturningToBase;
    }

    public void StartPlayWithAyu(Vector3 center, Vector3 rightDir)
    {
        currentState = MoveState.PlayingWithAyu;
        playCenter = center;
        playRightDir = rightDir;
        playStep = 0;
        playStepTimer = 0f;
        hopTimer = 0f;
    }

    private void UpdatePlayingWithAyu()
    {
        if (playStep == 0)
        {
            Vector3 mySpot = playCenter + playRightDir * 0.65f;
            if (HorizontalDistance(transform.position, mySpot) <= 0.25f || playStepTimer > 2.5f)
            {
                playStep = 1;
                playStepTimer = 0f;
                stateTimer = 0f;
                currentTrickJump = 0;
                totalTrickJumps = 2;
                trickStartYaw = transform.eulerAngles.y;
            }
            else
            {
                playStepTimer += Time.deltaTime;
                PerformHopStep(mySpot, moveSpeed);
            }
        }
        else if (playStep == 1)
        {
            if (!RunSingleSpinStep())
            {
                playStep = 2;
                playStepTimer = 0f;
            }
        }
        else if (playStep == 2)
        {
            playStepTimer += Time.deltaTime;
            Vector3 leftSpot = playCenter - playRightDir * 1.1f;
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
            Vector3 rightSpot = playCenter + playRightDir * 2.1f;
            PerformHopStep(rightSpot, moveSpeed * 1.15f);

            if (playStepTimer >= 1.5f)
            {
                playStep = 4;
                stateTimer = 0f;
                currentTrickJump = 0;
                totalTrickJumps = 1;
                trickStartYaw = transform.eulerAngles.y;
            }
        }
        else if (playStep == 4)
        {
            if (!RunSingleSpinStep())
            {
                currentVerticalOffset = 0f;
                PickNewWanderTarget();
            }
        }
    }

    public void StartExpedition(Transform leader, Transform goal)
    {
        expeditionLeader = leader;
        expeditionGoal = goal;
        hopTimer = 0f;
        currentState = MoveState.ExpeditionFollow;
    }

    private void UpdateExpeditionFollow()
    {
        if (expeditionLeader == null)
        {
            ReturnToBase();
            return;
        }

        float distToLeader = HorizontalDistance(transform.position, expeditionLeader.position);
        if (distToLeader > 2.5f)
        {
            PerformHopStep(expeditionLeader.position, moveSpeed * 1.25f);
        }
        else
        {
            currentVerticalOffset = 0f;
            hopTimer = 0f;
            if (expeditionGoal != null) RotateTowards(expeditionGoal.position);
        }
    }

    public void ReturnToBase()
    {
        hopTimer = 0f;
        currentState = MoveState.ReturningToBase;
    }

    private void UpdateReturningToBase()
    {
        if (homeCenter == null)
        {
            PickNewWanderTarget();
            return;
        }

        if (HorizontalDistance(transform.position, homeCenter.position) <= homeRadius * 0.7f)
        {
            EnterSittingState(initialSit: false);
        }
        else
        {
            PerformHopStep(homeCenter.position, moveSpeed * 1.25f);
        }
    }

    private bool CanNoticePlayer()
    {
        if (playerTransform == null || playerCooldownTimer > 0f) return false;
        if (currentState == MoveState.SpinTrick || IsBusyInQuestOrPlay()) return false;

        float dist = HorizontalDistance(transform.position, playerTransform.position);
        float playerDistFromHome = HorizontalDistance(homeCenter.position, playerTransform.position);

        return dist <= playerDetectRadius && playerDistFromHome <= homeRadius + stopDistanceFromPlayer;
    }

    private void StartApproachingPlayer()
    {
        currentState = MoveState.ApproachingPlayer;
        wasVisitingPlayer = true;
        hopTimer = 0f;
        targetMoveTimer = 0f;
    }

    private void UpdateWandering()
    {
        targetMoveTimer += Time.deltaTime;

        if (targetMoveTimer >= maxTimeToReachTarget || IsObstacleAhead(currentTarget))
        {
            PickNewWanderTarget();
            return;
        }

        if (HorizontalDistance(transform.position, currentTarget) <= 0.18f)
        {
            FinishHopAndSit(visitedPlayer: false);
            return;
        }

        PerformHopStep(currentTarget, moveSpeed);
    }

    private void UpdateApproachingPlayer()
    {
        if (playerTransform == null)
        {
            FinishHopAndSit(visitedPlayer: false);
            return;
        }

        targetMoveTimer += Time.deltaTime;

        if (targetMoveTimer >= maxTimeToReachTarget)
        {
            playerCooldownTimer = playerRevisitCooldown;
            wasVisitingPlayer = false;
            PickNewWanderTarget();
            return;
        }

        if (HorizontalDistance(homeCenter.position, playerTransform.position) > homeRadius + 2f)
        {
            FinishHopAndSit(visitedPlayer: true);
            return;
        }

        float distToPlayer = HorizontalDistance(transform.position, playerTransform.position);

        if (distToPlayer <= stopDistanceFromPlayer || IsObstacleAhead(playerTransform.position))
        {
            FinishHopAndSit(visitedPlayer: true);
            return;
        }

        PerformHopStep(playerTransform.position, moveSpeed);
    }

    private void FinishHopAndSit(bool visitedPlayer)
    {
        currentVerticalOffset = 0f;
        hopTimer = 0f;

        if (visitedPlayer)
            playerCooldownTimer = playerRevisitCooldown;

        if (Random.value <= spinTrickChance)
            StartSpinTrick();
        else
            EnterSittingState(initialSit: false);
    }

    private void EnterSittingState(bool initialSit)
    {
        currentState = MoveState.Sitting;
        currentVerticalOffset = 0f;
        stateTimer = initialSit ? 1.5f : Random.Range(minSitTime, maxSitTime);
    }

    private void UpdateSitting()
    {
        if (wasVisitingPlayer && playerTransform != null)
            RotateTowards(playerTransform.position);

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            wasVisitingPlayer = false;
            PickNewWanderTarget();
        }
    }

    private void StartSpinTrick()
    {
        currentState = MoveState.SpinTrick;
        stateTimer = 0f;
        currentTrickJump = 0;

        int minJ = Mathf.Max(1, minTrickJumps);
        int maxJ = Mathf.Max(minJ, maxTrickJumps);
        totalTrickJumps = Random.Range(minJ, maxJ + 1);

        trickStartYaw = transform.eulerAngles.y;
    }

    private void UpdateSpinTrick()
    {
        if (!RunSingleSpinStep())
        {
            currentVerticalOffset = 0f;
            EnterSittingState(initialSit: false);
        }
    }

    private bool RunSingleSpinStep()
    {
        float singleDuration = Mathf.Max(0.1f, trickSingleHopDuration);
        stateTimer += Time.deltaTime;
        float t = Mathf.Clamp01(stateTimer / singleDuration);

        currentVerticalOffset = 4f * trickHopHeight * t * (1f - t);

        float completedAngle = currentTrickJump * 360f * spinsPerTrickJump;
        float currentJumpAngle = Mathf.SmoothStep(0f, 360f * spinsPerTrickJump, t);

        Vector3 euler = transform.eulerAngles;
        euler.y = trickStartYaw + completedAngle + currentJumpAngle;
        transform.eulerAngles = euler;

        if (t >= 1f)
        {
            currentTrickJump++;
            stateTimer = 0f;
            if (currentTrickJump >= totalTrickJumps)
            {
                currentVerticalOffset = 0f;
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
            if (hopTimer >= totalCycle)
                hopTimer = 0f;
        }
    }

    private void PickNewWanderTarget()
    {
        Vector3 bestPoint = homeCenter.position;

        for (int i = 0; i < 20; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minStepDistance, wanderRadius);
            Vector3 candidate = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

            Vector3 offsetFromHome = candidate - homeCenter.position;
            offsetFromHome.y = 0f;

            if (offsetFromHome.magnitude > homeRadius)
                candidate = homeCenter.position + offsetFromHome.normalized * Random.Range(0.5f, homeRadius * 0.85f);

            if (HorizontalDistance(transform.position, candidate) >= minStepDistance * 0.7f && !IsObstacleAhead(candidate))
            {
                bestPoint = candidate;
                break;
            }
        }

        currentTarget = bestPoint;
        hopTimer = 0f;
        targetMoveTimer = 0f;
        currentState = MoveState.Wandering;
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
        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.25f, dir.normalized, obstacleCheckDistance);

        foreach (var hit in hits)
        {
            if (hit.collider.isTrigger) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (playerTransform != null && (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform))) continue;
            if (AyuAI.Instance != null && (hit.transform == AyuAI.Instance.transform || hit.transform.IsChildOf(AyuAI.Instance.transform))) continue;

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
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, playerDetectRadius);

        if (homeCenter != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(homeCenter.position, homeRadius);
        }
    }
}
