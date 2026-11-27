
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControl : MonoBehaviour
{
    [Header("Lane Movement")]
    [SerializeField] float[] lanes = { -2f, 0f, 2f };
    [SerializeField] float laneChangeSpeed = 12f;

    int currentLane = 1;
    float targetX;

    Animator playerAnimator;
    Rigidbody rb;
    Collider playerCollider;
    private bool jumpLeftGround;

    [Header("Jump")]
    [SerializeField] float jumpStrength = 7f;

    bool isGrounded = false;

    private static readonly int Slide = Animator.StringToHash("Slide");
    private GameOver gameOver;
    private RunnerAudio runnerAudio;
    private bool jumpSoundPending;

    private bool CanControl => gameOver == null || gameOver.State == RunState.Playing;
    internal bool AllowsFootsteps => CanControl && isGrounded && !isSliding;


    [Header("Slide")]
    [SerializeField, Min(0.34f)] float slideHeight = 0.68f;
    [SerializeField, Min(0.1f)] float slideDuration = 1.20f;

    CapsuleCollider capsule;
    float standingHeight;
    Vector3 standingCenter;
    float slideEndsAt;
    bool isSliding;
    readonly Collider[] standingHits = new Collider[12];

    private static readonly int Sliding = Animator.StringToHash("IsSliding");

    private void Awake()
    {
        playerAnimator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        capsule = playerCollider as CapsuleCollider;
        if (capsule != null && capsule.direction == 1)
        {
            standingHeight = capsule.height;
            standingCenter = capsule.center;
        }
        else
        {
            capsule = null;
        }
        gameOver = GetComponent<GameOver>();
        if (!TryGetComponent(out runnerAudio))
            runnerAudio = gameObject.AddComponent<RunnerAudio>();

        targetX = lanes[currentLane];
    }

    internal void LockAfterDeath()
    {
        targetX = rb.position.x;
        jumpSoundPending = false;
        jumpLeftGround = false;
        EndSlide();
        playerAnimator.ResetTrigger("Jump");
        playerAnimator.ResetTrigger("Run");
        playerAnimator.ResetTrigger(Slide);

        // Anchor the visual root to the physics pose and stop any queued motion.
        Vector3 deathPosition = rb.position;
        Quaternion deathRotation = rb.rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.isKinematic = true;
        transform.SetPositionAndRotation(deathPosition, deathRotation);
    }

    private void OnDisable()
    {
        EndSlide();
    }

    public void OnCrouch(InputValue value)
    {
        if (!value.isPressed || !isGrounded || isSliding || capsule == null || !CanControl)
            return;

        // Accept slide input from locomotion or while blending back into it.
        AnimatorStateInfo state = playerAnimator.IsInTransition(0)
            ? playerAnimator.GetNextAnimatorStateInfo(0)
            : playerAnimator.GetCurrentAnimatorStateInfo(0);
        if (!state.IsName("Fast Run"))
            return;

        float height = Mathf.Clamp(slideHeight, 2f * capsule.radius, standingHeight);
        capsule.height = height;
        capsule.center = standingCenter + Vector3.down * ((standingHeight - height) * 0.5f);
        slideEndsAt = Time.fixedTime + slideDuration;
        isSliding = true;
        playerAnimator.SetBool(Sliding, true);
        playerAnimator.SetTrigger(Slide);
        runnerAudio?.BeginSlide();
    }

    private void EndSlide()
    {
        if (!isSliding)
            return;

        isSliding = false;
        capsule.height = standingHeight;
        capsule.center = standingCenter;
        playerAnimator.ResetTrigger(Slide);
        playerAnimator.SetBool(Sliding, false);
        runnerAudio?.EndSlide();
    }

    private bool CanStand()
    {
        var body = capsule.transform;
        float radius = capsule.radius * Mathf.Max(Mathf.Abs(body.lossyScale.x), Mathf.Abs(body.lossyScale.z));
        Vector3 currentTop = body.TransformPoint(capsule.center + Vector3.up * (capsule.height * 0.5f - capsule.radius));
        Vector3 standingTop = body.TransformPoint(standingCenter + Vector3.up * (standingHeight * 0.5f - capsule.radius));
        int hits = Physics.OverlapCapsuleNonAlloc(currentTop, standingTop, radius, standingHits,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (hits == standingHits.Length)
            return false;

        for (int i = 0; i < hits; i++)
        {
            if (standingHits[i].attachedRigidbody != rb && !standingHits[i].transform.IsChildOf(transform))
                return false;
        }

        return true;
    }

    private void FixedUpdate()
    {
        if (!CanControl)
            return;

        HandleMovement();
        if (jumpSoundPending && rb.linearVelocity.y > .05f)
            jumpLeftGround = true;
        CheckInitialGround();
        if (isSliding && Time.fixedTime >= slideEndsAt && CanStand())
            EndSlide();
    }

    public void OnMove(InputValue value)
    {
        if (!CanControl)
            return;

        Vector2 movement = value.Get<Vector2>();

        if (movement.x > 0.5f)
        {
            currentLane = Mathf.Min(currentLane + 1, lanes.Length - 1);
            targetX = lanes[currentLane];
        }
        else if (movement.x < -0.5f)
        {
            currentLane = Mathf.Max(currentLane - 1, 0);
            targetX = lanes[currentLane];
        }
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && isGrounded && CanControl)
        {
            if (isSliding)
            {
                if (!CanStand())
                    return;
                EndSlide();
            }

            playerAnimator.ResetTrigger(Slide);
            playerAnimator.ResetTrigger("Run");
            rb.AddForce(Vector3.up * jumpStrength, ForceMode.Impulse);

            playerAnimator.SetTrigger("Jump");
            jumpSoundPending = true;
            runnerAudio?.Takeoff();

            isGrounded = false;
            jumpLeftGround = false;
        }
    }

    private void HandleMovement()
    {
        Vector3 currentPosition = rb.position;

        float newX = Mathf.MoveTowards(
            currentPosition.x,
            targetX,
            laneChangeSpeed * Time.fixedDeltaTime
        );

        Vector3 newPosition = new Vector3(
            newX,
            currentPosition.y,
            currentPosition.z
        );

        rb.MovePosition(newPosition);
    }

    private void CheckInitialGround()
    {
        if (isGrounded || jumpSoundPending || rb.linearVelocity.y > .05f)
            return;

        Bounds bounds = playerCollider.bounds;
        if (Physics.Raycast(bounds.center, Vector3.down, out RaycastHit hit,
                bounds.extents.y + .03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider.CompareTag("Ground") && hit.normal.y > .5f)
        {
            isGrounded = true;
            playerAnimator.SetTrigger("Run");
        }
    }

    private void OnCollisionEnter(Collision collision) => CompleteJumpOnContact(collision);

    private void OnCollisionStay(Collision collision) => CompleteJumpOnContact(collision);

    private void CompleteJumpOnContact(Collision collision)
    {
        if (!CanControl || !jumpSoundPending || !jumpLeftGround || rb.linearVelocity.y > .05f ||
            !collision.gameObject.CompareTag("Ground"))
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y <= .5f)
                continue;

            jumpSoundPending = false;
            isGrounded = true;
            if (gameOver == null || !gameOver.GameOverFix())
            {
                playerAnimator.SetTrigger("Run");
                runnerAudio?.Land();
            }
            return;
        }
    }
}
