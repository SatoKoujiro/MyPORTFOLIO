using UnityEngine;

public class GuardAI : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 1.6f;
    [SerializeField] private float viewDistance = 6f;
    [SerializeField] private float viewAngle = 70f;
    [SerializeField] private float crouchingViewDistance = 3.5f;
    [SerializeField] private float searchDuration = 4f;

    private Rigidbody2D body;
    private Collider2D guardCollider;
    private Transform playerTransform;
    private PlayerController player;
    private Collider2D playerCollider;
    private GameManager gameManager;
    private GuardVision vision;
    private Vector2[] patrolPoints;
    private Vector2 lastKnownPlayerPosition;
    private LayerMask wallMask;
    private int nextPatrolPoint;
    private bool isSearching;
    private float searchTimeRemaining;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        guardCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (playerTransform == null || gameManager == null)
        {
            return;
        }

        if (CanDetectPlayer())
        {
            isSearching = true;
            searchTimeRemaining = searchDuration;
            lastKnownPlayerPosition = playerTransform.position;
            gameManager.SetAlerted();
        }
        else if (isSearching)
        {
            searchTimeRemaining -= Time.deltaTime;
            if (searchTimeRemaining <= 0f)
            {
                isSearching = false;
            }
        }

        if (isSearching && guardCollider != null && playerCollider != null
            && guardCollider.IsTouching(playerCollider))
        {
            gameManager.CatchPlayer();
        }
    }

    private void FixedUpdate()
    {
        if (playerTransform == null || patrolPoints == null || patrolPoints.Length < 2)
        {
            return;
        }

        Vector2 destination;
        if (isSearching)
        {
            destination = lastKnownPlayerPosition;
        }
        else
        {
            destination = patrolPoints[nextPatrolPoint];
            if (Vector2.Distance(body.position, destination) < 0.15f)
            {
                nextPatrolPoint = (nextPatrolPoint + 1) % patrolPoints.Length;
                destination = patrolPoints[nextPatrolPoint];
            }
        }

        Vector2 direction = destination - body.position;
        if (direction.sqrMagnitude > 0.01f)
        {
            direction.Normalize();
            float rotation = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            body.MoveRotation(rotation);
            body.MovePosition(body.position + direction * moveSpeed * Time.fixedDeltaTime);
        }
    }

    private bool CanDetectPlayer()
    {
        Vector2 directionToPlayer = (Vector2)playerTransform.position - body.position;
        float distanceToPlayer = directionToPlayer.magnitude;
        if (distanceToPlayer <= 0.01f)
        {
            return true;
        }

        float currentViewDistance = player.IsCrouching
            ? crouchingViewDistance
            : viewDistance;
        if (vision != null)
        {
            vision.SetViewDistance(currentViewDistance);
        }

        bool isInsideView = distanceToPlayer <= currentViewDistance
            && Vector2.Angle(transform.up, directionToPlayer) <= viewAngle * 0.5f;

        if (!isInsideView)
        {
            return false;
        }

        RaycastHit2D wallHit = Physics2D.Linecast(body.position, playerTransform.position, wallMask);
        return wallHit.collider == null;
    }

    public void Setup(Transform target, PlayerController playerController, GameManager manager,
        Vector2[] route, float speed, float visionDistance, float visionAngle, LayerMask obstacles)
    {
        playerTransform = target;
        player = playerController;
        playerCollider = playerController.GetComponent<Collider2D>();
        gameManager = manager;
        patrolPoints = (Vector2[])route.Clone();
        nextPatrolPoint = 1;
        body.rotation = GetRotation(route[1] - route[0]);
        moveSpeed = speed;
        viewDistance = visionDistance;
        viewAngle = visionAngle;
        wallMask = obstacles;
    }

    public void SetVision(GuardVision guardVision)
    {
        vision = guardVision;
    }

    public void ResetGuard()
    {
        body.position = patrolPoints[0];
        transform.position = patrolPoints[0];
        body.rotation = GetRotation(patrolPoints[1] - patrolPoints[0]);
        nextPatrolPoint = 1;
        isSearching = false;
        searchTimeRemaining = 0f;
        if (vision != null)
        {
            vision.SetViewDistance(viewDistance);
        }
    }

    private float GetRotation(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
    }
}
