using UnityEngine;

public class TeleportEnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Search,
        Teleport
    }
    public Transform player;
    public Transform[] patrolPoints;
    public LayerMask obstacleLayer;
    public float moveSpeed = 4f;
    public float detectionRange = 1f;
    public float scanInterval = 0.5f;
    public float chaseMemoryTime = 8f;
    public float attackRange = 1f;
    public int attackDamage = 15;
    public float attackCooldown = 2f;
    public float searchTime = 3f;
    public float teleportTriggerDistance = 5f;
    public float teleportDistanceFromPlayer = 2f;
    public float teleportCooldown = 5f;
    public float obstacleCheckRadius = 0.35f;
    public EnemyState currentState = EnemyState.Patrol;
    private int currentPatrolPoint = 0;
    private Vector2 lastKnownPlayerPosition;
    private float chaseTimer;
    private float searchTimer;
    private float nextAttackTime;
    private float nextScanTime;
    private float nextTeleportTime;
    private bool playerDetected = false;
    private void Update()
    {
        if (Time.time >= nextScanTime)
        {
            ScanForPlayer();

            nextScanTime =
                Time.time + scanInterval;
        }

        switch (currentState)
        {
            case EnemyState.Idle:
                Idle();
                break;

            case EnemyState.Patrol:
                Patrol();
                break;

            case EnemyState.Chase:
                Chase();
                break;

            case EnemyState.Attack:
                Attack();
                break;

            case EnemyState.Search:
                Search();
                break;

            case EnemyState.Teleport:
                Teleport();
                break;
        }
    }
    private void Idle()
    {
        if (playerDetected)
        {
            currentState =
                EnemyState.Chase;
        }
    }
    private void Patrol()
    {
        if (playerDetected)
        {
            currentState =
                EnemyState.Chase;

            return;
        }
        if (patrolPoints == null ||
            patrolPoints.Length == 0)
        {
            return;
        }

        Transform targetPoint =
            patrolPoints[currentPatrolPoint];

        MoveTowards(targetPoint.position);

        float distance =
            Vector2.Distance(
                transform.position,
                targetPoint.position
            );
        if (distance < 0.2f)
        {
            currentPatrolPoint++;

            if (currentPatrolPoint >= patrolPoints.Length)
            {
                currentPatrolPoint = 0;
            }
        }
    }
    private void Chase()
    {
        if (player == null)
        {
            currentState =
                EnemyState.Patrol;

            return;
        }

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );

        if (distance <= attackRange)
        {
            currentState =
                EnemyState.Attack;

            return;
        }

        if (distance >= teleportTriggerDistance &&
            Time.time >= nextTeleportTime)
        {
            currentState =
                EnemyState.Teleport;

            return;
        }
        MoveTowards(player.position);
        lastKnownPlayerPosition =
            player.position;
        chaseTimer -= Time.deltaTime;
        if (chaseTimer <= 0f)
        {
            playerDetected = false;

            searchTimer =
                searchTime;

            currentState =
                EnemyState.Search;

            Debug.Log(
                "Teleport Enemy: Player lost. Searching."
            );
        }
    }
    private void Attack()
    {
        if (player == null)
        {
            currentState =
                EnemyState.Patrol;

            return;
        }

        float distance =
            Vector2.Distance(
                transform.position,
                player.position
            );
        if (distance > attackRange)
        {
            currentState =
                EnemyState.Chase;

            return;
        }
        if (Time.time >= nextAttackTime)
        {
            PlayerController playerController =
                player.GetComponent<PlayerController>();

            if (playerController != null)
            {
                playerController.TakeDamage(
                    attackDamage
                );
            }
            Debug.Log(
                "Teleport Enemy attacks!"
            );

            nextAttackTime =
                Time.time + attackCooldown;
        }
    }
    private void Search()
    {
        if (playerDetected)
        {
            currentState =
                EnemyState.Chase;

            return;
        }
        MoveTowards(
            lastKnownPlayerPosition
        );


        float distance =
            Vector2.Distance(
                transform.position,
                lastKnownPlayerPosition
            );
        if (distance < 0.2f)
        {
            searchTimer -=
                Time.deltaTime;

            if (searchTimer <= 0f)
            {
                currentState =
                    EnemyState.Patrol;

                Debug.Log(
                    "Teleport Enemy: Search finished. Returning to Patrol."
                );
            }
        }
    }
    private void Teleport()
    {
        if (player == null)
        {
            currentState =
                EnemyState.Patrol;

            return;
        }


        Debug.Log(
            "Teleport Enemy: TELEPORT!"
        );
        Vector2 direction =
            (
                (Vector2)player.position -
                (Vector2)transform.position
            ).normalized;

        Vector2[] possiblePositions =
        {
            (Vector2)player.position +
                direction * teleportDistanceFromPlayer,

            (Vector2)player.position -
                direction * teleportDistanceFromPlayer,

            (Vector2)player.position +
                Vector2.up * teleportDistanceFromPlayer,

            (Vector2)player.position +
                Vector2.down * teleportDistanceFromPlayer,

            (Vector2)player.position +
                Vector2.left * teleportDistanceFromPlayer,

            (Vector2)player.position +
                Vector2.right * teleportDistanceFromPlayer
        };
        foreach (Vector2 position in possiblePositions)
        {
            if (IsPositionSafe(position))
            {
                transform.position =
                    position;

                Debug.Log(
                    "Teleport successful!"
                );

                nextTeleportTime =
                    Time.time + teleportCooldown;

                currentState =
                    EnemyState.Chase;

                return;
            }
        }

        Debug.Log(
            "Teleport failed: no safe destination."
        );

        // Don't spam teleport every frame.
        nextTeleportTime =
            Time.time + 1f;

        currentState =
            EnemyState.Chase;
    }
    private bool IsPositionSafe(Vector2 position)
    {
        Collider2D obstacle =
            Physics2D.OverlapCircle(
                position,
                obstacleCheckRadius,
                obstacleLayer
            );

        return obstacle == null;
    }

    private void ScanForPlayer()
    {
        if (player == null)
        {
            return;
        }

        Collider2D[] objects =
            Physics2D.OverlapCircleAll(
                transform.position,
                detectionRange
            );

        foreach (Collider2D obj in objects)
        {
            if (obj.CompareTag("Player"))
            {
                playerDetected = true;

                lastKnownPlayerPosition =
                    player.position;

                chaseTimer =
                    chaseMemoryTime;

                currentState =
                    EnemyState.Chase;

                Debug.Log(
                    "Teleport Enemy: 360° PLAYER DETECTED!"
                );

                return;
            }
        }
    }

    private void MoveTowards(Vector2 target)
    {
        Vector2 currentPosition =
            transform.position;


        Vector2 direction =
            (target - currentPosition).normalized;

        transform.position +=
            (Vector3)(
                direction *
                moveSpeed *
                Time.deltaTime
            );

        if (direction != Vector2.zero)
        {
            float angle =
                Mathf.Atan2(
                    direction.y,
                    direction.x
                ) * Mathf.Rad2Deg;


            transform.rotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    angle
                );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );

        Gizmos.DrawWireSphere(
            transform.position,
            teleportTriggerDistance
        );
    }
}