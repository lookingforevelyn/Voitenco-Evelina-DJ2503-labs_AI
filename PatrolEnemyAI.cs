using UnityEngine;

public class PatrolEnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Search
    }


    public Transform player;
    public Transform[] patrolPoints;
    public LayerMask obstacleLayer;
    public float moveSpeed = 2f;
    public float detectionRange = 6f;
    [Range(0f, 360f)]
    public float fieldOfView = 180f;
    public float attackRange = 1f;
    public int attackDamage = 10;
    public float attackCooldown = 1.5f;
    public float searchTime = 3f;
    public EnemyState currentState = EnemyState.Patrol;
    private int currentPatrolPoint = 0;
    private Vector2 lastKnownPlayerPosition;
    private float searchTimer;
    private float nextAttackTime;
    private void Update()
    {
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
        }
    }
    private void Idle()
    {
        if (CanSeePlayer())
        {
            currentState = EnemyState.Chase;
        }
    }
    private void Patrol()
    {
        if (CanSeePlayer())
        {
            lastKnownPlayerPosition = player.position;
            currentState = EnemyState.Chase;
            return;
        }

        if (patrolPoints.Length == 0)
            return;

        Transform targetPoint = patrolPoints[currentPatrolPoint];

        MoveTowards(targetPoint.position);

        float distance = Vector2.Distance(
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
        return;

    float distance =
        Vector2.Distance(
            transform.position,
            player.position
        );

    if (distance <= attackRange)
    {
        currentState = EnemyState.Attack;
        return;
    }

    if (CanSeePlayer())
    {
        lastKnownPlayerPosition = player.position;

        MoveTowards(player.position);
    }
    else
    {
        lastKnownPlayerPosition = player.position;
        searchTimer = searchTime;
        currentState = EnemyState.Search;
        Debug.Log("Player lost. Entering Search.");
    }
}
    private void Attack()
    {
        if (player == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance > attackRange)
        {
            currentState = EnemyState.Chase;
            return;
        }

        if (Time.time >= nextAttackTime)
        {
            PlayerController playerController =
                player.GetComponent<PlayerController>();

            if (playerController != null)
            {
                playerController.TakeDamage(attackDamage);
            }

            Debug.Log("Standard Enemy attacks!");

            nextAttackTime = Time.time + attackCooldown;
        }
    }
    private void Search()
    {
        if (CanSeePlayer())
        {
            currentState = EnemyState.Chase;
            return;
        }
        MoveTowards(lastKnownPlayerPosition);
        float distance = Vector2.Distance(
            transform.position,
            lastKnownPlayerPosition
        );
        if (distance < 0.2f)
        {
            searchTimer -= Time.deltaTime;

            if (searchTimer <= 0)
            {
                currentState = EnemyState.Patrol;
            }
        }
    }
    private bool CanSeePlayer()
    {
        if (player == null)
            return false;

        Vector2 directionToPlayer =
            player.position - transform.position;

        float distanceToPlayer = directionToPlayer.magnitude;

        if (distanceToPlayer > detectionRange)
            return false;

        directionToPlayer.Normalize();

        float angle = Vector2.Angle(
            transform.right,
            directionToPlayer
        );

        if (angle > fieldOfView / 2f)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(
            transform.position,
            directionToPlayer,
            distanceToPlayer,
            obstacleLayer
        );

        if (hit.collider != null)
        {
            return false;
        }

        return true;
    }

    private void MoveTowards(Vector2 target)
{
    Vector2 currentPosition = transform.position;

    Vector2 direction =
        (target - currentPosition).normalized;

    transform.position +=
        (Vector3)(direction * moveSpeed * Time.deltaTime);

    if (direction != Vector2.zero)
    {
        float angle =
            Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0, 0, angle);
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
    }
}