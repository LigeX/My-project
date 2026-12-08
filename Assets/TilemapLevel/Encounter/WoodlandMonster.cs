using UnityEngine;

public sealed class WoodlandMonster : MonoBehaviour
{
    private enum Phase { Idle, Chase, Windup, Strike, Recovery }

    [SerializeField] private WoodlandPlayer target;
    [SerializeField] private Collider2D targetCollider;
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private SpriteRenderer swipe;
    [SerializeField] private float detectionRange = 5.5f;
    [SerializeField] private float chaseSpeed = 2.1f;
    [SerializeField] private float attackReach = 1.4f;
    [SerializeField] private float windupDuration = 0.55f;
    [SerializeField] private float strikeDuration = 0.18f;
    [SerializeField] private float recoveryDuration = 0.75f;
    [SerializeField] private Vector2 walkLimits = new Vector2(-16.4f, -8.6f);

    private Phase phase;
    private float elapsed;
    private int facing = -1;
    private bool hitAttempted;
    private float homeX;

    [SerializeField] private Sprite[] crabDeath;
    private const float DeathDuration = 0.9f;
    private float deathElapsed;

    public int Health { get; private set; } = 3;

    public bool TryReceiveStrike(Vector2 origin, int direction, float reach)
    {
        if (Health <= 0) return false;
        Vector2 offset = (Vector2)transform.position - origin;
        float forward = offset.x * direction;
        if (forward < 0 || forward > reach + 0.45f || Mathf.Abs(offset.y) > 0.65f) return false;

        Health--;
        if (Health == 0)
        {
            if (crabDeath == null || crabDeath.Length == 0)
            {
                gameObject.SetActive(false);
                return true;
            }

            deathElapsed = 0;
            swipe.enabled = false;
            body.color = Color.white;
            body.sprite = crabDeath[0];
        }
        else hurtFlash = 0.12f;
        return true;
    }

    private float hurtFlash;

    private void Awake()
    {
        homeX = transform.position.x;
        previousAnimationPosition = transform.position;
        swipe.enabled = false;
    }

    private void Update()
    {
        if (Health == 0)
        {
            deathElapsed += Time.deltaTime;
            if (deathElapsed >= DeathDuration) gameObject.SetActive(false);
            else body.sprite = crabDeath[Frame(deathElapsed, DeathDuration, crabDeath.Length)];
            return;
        }

        if (target == null || targetCollider == null) return;
        elapsed += Time.deltaTime;
        Vector2 offset = target.transform.position - transform.position;
        bool detected = Mathf.Abs(offset.x) <= detectionRange && Mathf.Abs(offset.y) <= 1.3f;
        switch (phase)
        {
            case Phase.Idle:
            case Phase.Chase:
                if (!detected)
                {
                    Enter(Phase.Idle);
                    WalkTo(homeX);
                    break;
                }
                facing = offset.x < 0 ? -1 : 1;
                if (Mathf.Abs(offset.x) <= attackReach - 0.25f && Mathf.Abs(offset.y) < 0.75f)
                    Enter(Phase.Windup);
                else
                {
                    Enter(Phase.Chase);
                    WalkTo(target.transform.position.x);
                }
                break;
            case Phase.Windup:
                if (elapsed >= windupDuration) Enter(Phase.Strike);
                break;
            case Phase.Strike:
                if (elapsed >= strikeDuration) Enter(Phase.Recovery);
                break;
            case Phase.Recovery:
                if (elapsed >= recoveryDuration) Enter(Phase.Idle);
                break;
        }
        if (phase == Phase.Strike && !hitAttempted && IsTargetInStrike())
        {
            hitAttempted = true;
            target.TakeHit(facing);
        }
        Animate();
        hurtFlash = Mathf.Max(0, hurtFlash - Time.deltaTime);
        if (hurtFlash > 0) body.color = new Color(1, 0.48f, 0.48f);
        else if (crabIdle != null && crabIdle.Length == 5) body.color = Color.white;
    }

    private void Enter(Phase next)
    {
        if (phase == next) return;
        phase = next;
        elapsed = 0;
        if (next == Phase.Strike) hitAttempted = false;
    }

    private void WalkTo(float destination)
    {
        var position = transform.position;
        float next = Mathf.MoveTowards(position.x, Mathf.Clamp(destination, walkLimits.x, walkLimits.y),
            chaseSpeed * Time.deltaTime);
        if (!Mathf.Approximately(next, position.x)) facing = next < position.x ? -1 : 1;
        position.x = next;
        transform.position = position;
    }

    private bool IsTargetInStrike()
    {
        Bounds player = targetCollider.bounds;
        Vector3 origin = transform.position;
        float end = origin.x + facing * attackReach;
        return player.max.x > Mathf.Min(origin.x, end) && player.min.x < Mathf.Max(origin.x, end)
            && player.max.y > origin.y - 0.36f && player.min.y < origin.y + 0.48f;
    }

    [SerializeField] private Sprite[] crabIdle;
    [SerializeField] private Sprite[] crabWalk;
    [SerializeField] private Sprite[] crabAttack;

    private float walkAnimationTime;
    private Vector3 previousAnimationPosition;

    private void Animate()
    {
        if (crabIdle != null && crabIdle.Length == 5 &&
            crabWalk != null && crabWalk.Length == 5 &&
            crabAttack != null && crabAttack.Length >= 6)
        {
            AnimateCrab();
            return;
        }

        AnimatePlaceholder();
    }

    private void AnimateCrab()
    {
        bool movedThisFrame = Mathf.Abs(transform.position.x - previousAnimationPosition.x) > 0.0001f;
        previousAnimationPosition = transform.position;
        body.flipX = facing < 0;
        float scaleOffset = (body.transform.localScale.y - 1f) * crabIdle[0].rect.height /
            (2f * crabIdle[0].pixelsPerUnit);
        body.transform.localPosition = new Vector3(0, -0.52f + scaleOffset, 0);
        swipe.enabled = false;
        switch (phase)
        {
            case Phase.Windup:
                body.sprite = crabAttack[Frame(elapsed, windupDuration, 5)];
                return;
            case Phase.Strike:
                body.sprite = crabAttack[5];
                ShowSwipe();
                return;
            case Phase.Recovery:
                body.sprite = crabIdle[0];
                return;
        }

        if (movedThisFrame)
        {
            walkAnimationTime += Time.deltaTime;
            body.sprite = crabWalk[Mathf.FloorToInt(walkAnimationTime * 10) % crabWalk.Length];
        }
        else
        {
            walkAnimationTime = 0;
            body.sprite = crabIdle[Mathf.FloorToInt(elapsed * 6) % crabIdle.Length];
        }
    }

    private static int Frame(float time, float duration, int count)
    {
        return Mathf.Clamp(Mathf.FloorToInt(time / Mathf.Max(duration, 0.001f) * count), 0, count - 1);
    }

    private void AnimatePlaceholder()
    {
        float windup = phase == Phase.Windup ? Mathf.Clamp01(elapsed / windupDuration) : 0;
        float strike = phase == Phase.Strike ? Mathf.Clamp01(elapsed / strikeDuration) : 0;
        float bob = phase == Phase.Chase ? Mathf.Abs(Mathf.Sin(elapsed * 13)) * 0.095f : 0;
        body.flipX = facing < 0;
        body.transform.localPosition = new Vector3(facing * (-0.15f * windup + (phase == Phase.Strike ? 0.22f : 0)), bob - 0.12f * windup, 0);
        body.transform.localScale = new Vector3(1 + windup * 0.13f, 1 - windup * 0.2f, 1);
        body.color = Color.Lerp(Color.white, new Color(1, 0.49f, 0.32f), windup);
        swipe.enabled = phase == Phase.Strike;
        if (swipe.enabled) ShowSwipe();
    }

    private void ShowSwipe()
    {
        float strike = Mathf.Clamp01(elapsed / strikeDuration);
        swipe.enabled = true;
        swipe.flipX = facing < 0;
        swipe.transform.localPosition = new Vector3(facing * attackReach * 0.56f, 0.02f, 0);
        swipe.transform.localScale = new Vector3(attackReach, 0.92f, 1);
        swipe.transform.localRotation = Quaternion.Euler(0, 0, facing * Mathf.Lerp(26, -22, strike));
        swipe.color = new Color(1, 0.83f, 0.62f, 1 - 0.65f * strike);
    }
}
