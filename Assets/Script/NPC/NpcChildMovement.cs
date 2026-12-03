using UnityEngine;

public class NpcChildMovement : MonoBehaviour
{
    public enum MovementAxis
    {
        Horizontal,
        Vertical,
        IdleOnly
    }

    [Header("Movement & Mode")]
    [SerializeField] private MovementAxis movementAxis = MovementAxis.Horizontal;
    [SerializeField] private Vector2 idleFacingDirection = new Vector2(0f, -1f);
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float minMoveTime = 1.0f;
    [SerializeField] private float maxMoveTime = 2.5f;
    [SerializeField] private float minIdleTime = 0.8f;
    [SerializeField] private float maxIdleTime = 2.0f;

    [Header("Player Slight Bounce (When NPC Moving)")]
    [SerializeField] private float playerBounceForce = 3.5f; // Jarak terpental kecil untuk MC
    [SerializeField] private bool turnAroundWhenHitPlayer = false;

    [Header("Visual & Animation (Top & Bottom)")]
    [SerializeField] private Animator topAnimator;
    [SerializeField] private Animator bottomAnimator;
    [SerializeField] private SpriteRenderer topSpriteRenderer;
    [SerializeField] private SpriteRenderer bottomSpriteRenderer;

    private Rigidbody2D rb;
    private Vector2 moveDir = Vector2.zero;
    private Vector2 lastMoveDir = new Vector2(0f, -1f);
    private float stateTimer = 0f;
    private bool isWaiting = true;
    private float collisionCooldown = 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (topSpriteRenderer == null && topAnimator != null)
            topSpriteRenderer = topAnimator.GetComponent<SpriteRenderer>();
        if (bottomSpriteRenderer == null && bottomAnimator != null)
            bottomSpriteRenderer = bottomAnimator.GetComponent<SpriteRenderer>();

        if (movementAxis == MovementAxis.IdleOnly)
        {
            lastMoveDir = idleFacingDirection.normalized;
            ApplyIdleFacing();
        }

        PickIdleState();
    }

    private void Update()
    {
        if (movementAxis == MovementAxis.IdleOnly)
        {
            moveDir = Vector2.zero;
            isWaiting = true;
            UpdateAnimators();
            return;
        }

        if (collisionCooldown > 0f)
            collisionCooldown -= Time.deltaTime;

        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            if (isWaiting)
            {
                PickDirection();
            }
            else
            {
                PickIdleState();
            }
        }

        UpdateAnimators();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        bool isMovingNow = movementAxis != MovementAxis.IdleOnly && !isWaiting && moveDir != Vector2.zero;

        if (isMovingNow)
        {
            SetFreezePosition(false);
            rb.MovePosition(rb.position + moveDir.normalized * moveSpeed * Time.fixedDeltaTime);
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
            SetFreezePosition(true);
        }
    }

    private void SetFreezePosition(bool freeze)
    {
        if (rb == null) return;

        rb.constraints = freeze
            ? RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation
            : RigidbodyConstraints2D.FreezeRotation;
    }

    private void PickIdleState()
    {
        isWaiting = true;
        moveDir = Vector2.zero;
        stateTimer = Random.Range(minIdleTime, maxIdleTime);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            SetFreezePosition(true);
        }
    }

    private void ApplyIdleFacing()
    {
        if (lastMoveDir.x != 0f)
        {
            bool flipX = lastMoveDir.x > 0f;
            if (topSpriteRenderer != null) topSpriteRenderer.flipX = flipX;
            if (bottomSpriteRenderer != null) bottomSpriteRenderer.flipX = flipX;
        }
    }

    private void PickDirection()
    {
        isWaiting = false;
        stateTimer = Random.Range(minMoveTime, maxMoveTime);

        if (rb != null)
        {
            SetFreezePosition(false);
        }

        Vector2[] directions = movementAxis == MovementAxis.Horizontal
            ? new Vector2[] { Vector2.left, Vector2.right }
            : new Vector2[] { Vector2.up, Vector2.down };

        // Jika arah sebelumnya ada di axis yang sama, balik arahnya saja (aman tanpa loop)
        if (movementAxis == MovementAxis.Horizontal && (lastMoveDir == Vector2.left || lastMoveDir == Vector2.right))
        {
            moveDir = lastMoveDir == Vector2.left ? Vector2.right : Vector2.left;
        }
        else if (movementAxis == MovementAxis.Vertical && (lastMoveDir == Vector2.up || lastMoveDir == Vector2.down))
        {
            moveDir = lastMoveDir == Vector2.up ? Vector2.down : Vector2.up;
        }
        else
        {
            moveDir = directions[Random.Range(0, directions.Length)];
        }

        lastMoveDir = moveDir;
    }

    private void UpdateAnimators()
    {
        bool movingNow = movementAxis != MovementAxis.IdleOnly && !isWaiting && moveDir != Vector2.zero;
        bool animIsMoving = movingNow;

        if (movingNow)
        {
            bool flipX = moveDir.x > 0f;
            if (topSpriteRenderer != null && moveDir.x != 0f) topSpriteRenderer.flipX = flipX;
            if (bottomSpriteRenderer != null && moveDir.x != 0f) bottomSpriteRenderer.flipX = flipX;
        }

        ApplyParamsToAnimator(topAnimator, animIsMoving, lastMoveDir);
        ApplyParamsToAnimator(bottomAnimator, animIsMoving, lastMoveDir);
    }

    private void ApplyParamsToAnimator(Animator anim, bool moving, Vector2 dir)
    {
        if (anim == null) return;
        anim.SetBool("isMoving", moving);
        anim.SetFloat("LastMoveX", dir.x);
        anim.SetFloat("LastMoveY", dir.y);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (movementAxis == MovementAxis.IdleOnly || isWaiting) return;

        // Saat NPC sedang jalan (Horizontal/Vertical) dan menabrak Player MC:
        // NPC tetap bisa bereaksi/terdorong ringan, dan MC terpental sedikit
        if (moveDir != Vector2.zero && collision.collider.CompareTag("Player"))
        {
            Rigidbody2D playerRb = collision.collider.GetComponent<Rigidbody2D>();
            if (playerRb != null)
            {
                Vector2 bounceDir = (collision.transform.position - transform.position).normalized;
                if (bounceDir == Vector2.zero)
                {
                    bounceDir = -moveDir.normalized;
                }

                playerRb.AddForce(bounceDir * playerBounceForce, ForceMode2D.Impulse);
            }

            if (turnAroundWhenHitPlayer && collisionCooldown <= 0f)
            {
                collisionCooldown = 0.2f;
                PickDirection();
            }

            return;
        }

        if (collisionCooldown > 0f) return;

        if (!collision.collider.CompareTag("Player"))
        {
            collisionCooldown = 0.2f;
            PickDirection();
        }
    }
}