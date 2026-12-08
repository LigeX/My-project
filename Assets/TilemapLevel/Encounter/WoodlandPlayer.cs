using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class WoodlandPlayer : MonoBehaviour
{
    [SerializeField] private Camera followCamera;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private float moveSpeed = 5.5f;
    [SerializeField] private float jumpSpeed = 8.5f;

    [SerializeField] private UnityEngine.Video.VideoPlayer weaponVideo;
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private Sprite[] walkFrames;
    private float walkAnimationTime;
    [SerializeField] private WoodlandMonster opponent;

    private const float SwingLength = 0.43f;
    private float swingTime;
    private int swingDirection;
    private bool strikeChecked;
    private bool pickupPlayed;
    private bool cutscene;
    private float cutsceneDeadline;

    private readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    private Rigidbody2D body;
    private Vector2 spawn;
    private Vector2 checkpoint;
    private bool fullScreenCutsceneLocked;
    private float move;
    private float jumpBuffer;
    private float invulnerability;
    private float knockback;
    public int Health { get; private set; } = 3;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spawn = checkpoint = body.position;
        if (attackFrames != null && attackFrames.Length == 4)
        {
            sprite.transform.localPosition = new Vector3(0, -0.47f, 0);
            sprite.sprite = attackFrames[3];
        }
    }

    private void Update()
    {
        if (fullScreenCutsceneLocked) return;
        jumpBuffer = Mathf.Max(0, jumpBuffer - Time.deltaTime);
        invulnerability = Mathf.Max(0, invulnerability - Time.deltaTime);
        knockback = Mathf.Max(0, knockback - Time.deltaTime);
        var keys = Keyboard.current;
        if (cutscene)
        {
            if ((keys != null && keys.escapeKey.wasPressedThisFrame) || Time.unscaledTime >= cutsceneDeadline) FinishPickup();
        }
        move = keys == null ? 0 :
            ((keys.dKey.isPressed || keys.rightArrowKey.isPressed) ? 1 : 0) -
            ((keys.aKey.isPressed || keys.leftArrowKey.isPressed) ? 1 : 0);
        if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame))
            jumpBuffer = 0.12f;
        sprite.flipX = move == 0 ? sprite.flipX : move < 0;
        sprite.color = invulnerability > 0 && Mathf.FloorToInt(invulnerability * 18) % 2 == 0
            ? new Color(1, 1, 1, 0.35f) : Color.white;
        if (body.position.y < -8 || (keys != null && keys.rKey.wasPressedThisFrame)) Respawn();
        UpdateSword(keys);
    }

    private void FixedUpdate()
    {
        if (fullScreenCutsceneLocked || knockback > 0) return;
        var velocity = body.linearVelocity;
        velocity.x = move * moveSpeed;
        if (jumpBuffer > 0)
        {
            int count = body.GetContacts(contacts);
            for (int i = 0; i < count; i++)
            {
                if (contacts[i].normal.y < 0.65f) continue;
                velocity.y = jumpSpeed;
                jumpBuffer = 0;
                break;
            }
        }
        body.linearVelocity = velocity;
    }

    private void LateUpdate()
    {
        if (followCamera == null) return;
        var position = followCamera.transform.position;
        position.x = Mathf.Lerp(position.x, Mathf.Clamp(transform.position.x, -11, 10),
            1 - Mathf.Exp(-8 * Time.deltaTime));
        followCamera.transform.position = position;
    }

    public bool TakeHit(int direction)
    {
        if (invulnerability > 0) return false;
        swingTime = 0;
        Health--;
        invulnerability = 0.75f;
        if (Health == 0) Respawn();
        else
        {
            knockback = 0.17f;
            body.linearVelocity = new Vector2(direction * 5.5f, 4f);
        }
        return true;
    }

    internal void SetCheckpoint(Vector2 position) => checkpoint = position;

    internal void SetFullScreenCutsceneLocked(bool locked)
    {
        fullScreenCutsceneLocked = locked;
        if (!locked) return;
        EndVideo();
        move = jumpBuffer = swingTime = 0;
        body.linearVelocity = Vector2.zero;
    }

    private void Respawn()
    {
        swingTime = 0;
        Health = 3;
        invulnerability = 0.75f;
        knockback = jumpBuffer = 0;
        body.position = checkpoint;
        transform.position = checkpoint;
        body.linearVelocity = Vector2.zero;
    }

    private void BeginPickup()
    {
        pickupPlayed = true;
        if (weaponVideo == null || weaponVideo.clip == null) return;

        cutscene = true;
        cutsceneDeadline = Time.unscaledTime + 15;
        weaponVideo.loopPointReached += PickupEnded;
        weaponVideo.errorReceived += PickupFailed;
        weaponVideo.Play();
    }

    private void PickupEnded(UnityEngine.Video.VideoPlayer video) => FinishPickup();
    private void PickupFailed(UnityEngine.Video.VideoPlayer video, string message) => FinishPickup();

    private void FinishPickup()
    {
        EndVideo();
    }

    private void OnDisable()
    {
        if (cutscene) EndVideo();
    }

    private void EndVideo()
    {
        if (!cutscene) return;
        cutscene = false;
        weaponVideo.loopPointReached -= PickupEnded;
        weaponVideo.errorReceived -= PickupFailed;
        weaponVideo.Stop();
    }

    private void UpdateSword(Keyboard keys)
    {
        bool nearWeapon = Vector2.Distance(body.position, spawn + Vector2.right * 0.8f) < 1.45f;
        if (!pickupPlayed && nearWeapon && keys != null && keys.eKey.wasPressedThisFrame)
        {
            BeginPickup();
            return;
        }

        if (attackFrames == null || attackFrames.Length != 4) return;
        if (swingTime <= 0 && knockback <= 0 && keys != null && keys.jKey.wasPressedThisFrame)
        {
            swingDirection = sprite.flipX ? -1 : 1;
            swingTime = SwingLength;
            strikeChecked = false;
        }

        if (swingTime <= 0)
        {
            bool walking = walkFrames != null && walkFrames.Length > 0 &&
                Mathf.Abs(move) > 0 && knockback <= 0 && Mathf.Abs(body.linearVelocity.x) > 0.05f &&
                Mathf.Abs(body.linearVelocity.y) < 0.1f && body.IsTouchingLayers();
            walkAnimationTime = walking ? walkAnimationTime + Time.deltaTime : 0;
            sprite.sprite = walking
                ? walkFrames[Mathf.FloorToInt(walkAnimationTime * 12) % walkFrames.Length]
                : attackFrames[3];
            return;
        }

        swingTime = Mathf.Max(0, swingTime - Time.deltaTime);
        float elapsed = SwingLength - swingTime;
        sprite.flipX = swingDirection < 0;
        sprite.sprite = attackFrames[elapsed < 0.12f ? 0 : elapsed < 0.20f ? 1 : elapsed < 0.34f ? 2 : 3];
        if (!strikeChecked && elapsed >= 0.20f)
        {
            strikeChecked = true;
            if (opponent != null) opponent.TryReceiveStrike(body.position, swingDirection, 0.9f);
        }
    }

    private void OnGUI()
    {
        if (cutscene)
        {
            float width = Mathf.Min(300, Screen.width * 0.35f);
            var rect = new Rect(Screen.width - width - 12, 12, width, width * 0.79f);
            var oldColor = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = oldColor;
            if (weaponVideo.texture != null) GUI.DrawTexture(rect, weaponVideo.texture, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(rect.x, rect.yMax + 4, width, 24), "Esc  Close video");
        }

        bool showPickupHint = !pickupPlayed && weaponVideo != null && weaponVideo.clip != null;
        GUI.Box(new Rect(12, 12, 265, showPickupHint ? 97 : 76), "");
        GUI.Label(new Rect(22, 17, 250, 20), $"HP {Health} / 3");
        GUI.Label(new Rect(22, 38, 250, 20), "A / D  Move    Space  Jump    R  Reset");
        string action = "J  Attack";
        if (opponent != null) action += opponent.Health > 0 ? $"    Crab HP {opponent.Health} / 3" : "    Crab defeated";
        GUI.Label(new Rect(22, 59, 250, 20), action);
        if (showPickupHint) GUI.Label(new Rect(22, 80, 250, 20), "E  Play weapon scene at the start");
    }
}
