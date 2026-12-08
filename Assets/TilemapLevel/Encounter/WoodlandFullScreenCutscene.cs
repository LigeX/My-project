using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public sealed class WoodlandFullScreenCutscene : MonoBehaviour
{
    [SerializeField] private WoodlandPlayer openingPlayer;
    [SerializeField] private WoodlandMonster openingMonster;

    private VideoPlayer video;
    private WoodlandPlayer player;
    private bool showing;
    private bool started;
    private bool resumeMonster;
    private float prepareDeadline;

    private void Awake()
    {
        video = GetComponent<VideoPlayer>();
        video.loopPointReached += EndCutscene;
        video.errorReceived += VideoFailed;
    }

    private void Start()
    {
        if (openingPlayer == null || !Play(openingPlayer)) return;
        resumeMonster = openingMonster != null && openingMonster.enabled;
        if (resumeMonster) openingMonster.enabled = false;
    }

    public bool Play(WoodlandPlayer traveler)
    {
        if (showing || video.clip == null) return false;
        player = traveler;
        showing = true;
        started = false;
        prepareDeadline = Time.unscaledTime + 10f;
        player.SetFullScreenCutsceneLocked(true);
        video.Play();
        return true;
    }

    private void Update()
    {
        if (!showing) return;
        started |= video.isPlaying;
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (!started && Time.unscaledTime >= prepareDeadline))
            EndCutscene(video);
    }

    private void OnGUI()
    {
        if (!showing) return;
        int previousDepth = GUI.depth;
        var previousColor = GUI.color;
        GUI.depth = -100;
        var screen = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = Color.black;
        GUI.DrawTexture(screen, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (video.texture != null) GUI.DrawTexture(screen, video.texture, ScaleMode.ScaleToFit);
        GUI.Label(new Rect(16, Screen.height - 36, 140, 22), "Esc  Skip");
        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }

    private void VideoFailed(VideoPlayer source, string message) => EndCutscene(source);

    private void EndCutscene(VideoPlayer source)
    {
        if (!showing) return;
        showing = false;
        source.Stop();
        if (player != null) player.SetFullScreenCutsceneLocked(false);
        if (resumeMonster && openingMonster != null) openingMonster.enabled = true;
        resumeMonster = false;
    }

    private void OnDisable() => EndCutscene(video);

    private void OnDestroy()
    {
        if (video == null) return;
        video.loopPointReached -= EndCutscene;
        video.errorReceived -= VideoFailed;
    }
}
