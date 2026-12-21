using UnityEngine;

public class Entity : MonoBehaviour
{
    protected FSM.StateMachine stateMachine;

    protected Rigidbody2D rb;
    protected Animator anim;
    protected SpriteRenderer sr;
    protected Collider2D bodyCollider;

    [Header("Collision Info")]
    [SerializeField] protected Transform groundCheck;
    [SerializeField] protected float groundCheckDistance;
    [Space]
    [SerializeField] protected Transform wallCheck;
    [SerializeField] protected float wallCheckDistance;
    [SerializeField] protected LayerMask whatIsGround;

    protected bool isGrounded;
    protected bool isWallDetected;

    protected int facingDirection = 1;
    protected bool facingRight = true;

    public Rigidbody2D RB => rb;
    public FSM.StateMachine StateMachine => stateMachine;
    public int FacingDirection => facingDirection;
    public bool IsGrounded => isGrounded;
    public bool IsWallDetected => isWallDetected;

    protected virtual void Start()
    {
        stateMachine = new FSM.StateMachine();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        sr = GetComponentInChildren<SpriteRenderer>();
        bodyCollider = GetComponent<Collider2D>();

        if (wallCheck == null || !wallCheck.IsChildOf(transform))
            wallCheck = transform;

        InitializeStateMachine();
    }

    protected virtual void InitializeStateMachine() { }

    protected virtual void Update()
    {
        if (stateMachine == null)
        {
            stateMachine = new FSM.StateMachine();
            InitializeStateMachine();
        }

        CollisionChecks();
    }

    protected virtual void CollisionChecks()
    {
        Vector2 origin = groundCheck.position;
        float halfWidth = bodyCollider != null ? bodyCollider.bounds.extents.x * 0.9f : 0f;

        isGrounded = Physics2D.Raycast(origin, Vector2.down, groundCheckDistance, whatIsGround)
                  || Physics2D.Raycast(new Vector2(origin.x - halfWidth, origin.y), Vector2.down, groundCheckDistance, whatIsGround)
                  || Physics2D.Raycast(new Vector2(origin.x + halfWidth, origin.y), Vector2.down, groundCheckDistance, whatIsGround);

        isWallDetected = Physics2D.Raycast(wallCheck.position, Vector2.right, wallCheckDistance * facingDirection, whatIsGround);
    }

    public void SetVelocity(float x, float y) => rb.velocity = new Vector2(x, y);

    public virtual void Flip()
    {
        facingDirection *= -1;
        facingRight = !facingRight;
        transform.Rotate(0, 180, 0);
    }

    public void DisableBody()
    {
        rb.velocity = Vector2.zero;
        rb.simulated = false;

        Collider2D body = GetComponent<Collider2D>();
        if (body != null)
            body.enabled = false;
    }

    protected Collider2D[] AttackHits(Vector2 offset, float radius)
    {
        Vector2 center = (Vector2)transform.position + new Vector2(facingDirection * offset.x, offset.y);
        return Physics2D.OverlapCircleAll(center, radius);
    }

    public virtual void AttackOver() { }
    public virtual void AttackHit() { }

    protected virtual void OnDrawGizmos()
    {
        if (Application.isPlaying)
            return;

        if (groundCheck != null)
            Gizmos.DrawLine(groundCheck.position, new Vector3(groundCheck.position.x, groundCheck.position.y - groundCheckDistance));
        if (wallCheck != null)
            Gizmos.DrawLine(wallCheck.position, new Vector3(wallCheck.position.x + wallCheckDistance * facingDirection, wallCheck.position.y));
    }
}
