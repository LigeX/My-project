using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(WoodlandFullScreenCutscene))]
public sealed class WoodlandGateCheckpoint : MonoBehaviour
{
    [SerializeField] private WoodlandMonster monster;
    [SerializeField] private Vector2 respawnPosition;

    private WoodlandFullScreenCutscene cutscene;
    private bool reached;

    private void Awake() => cutscene = GetComponent<WoodlandFullScreenCutscene>();

    private void OnTriggerStay2D(Collider2D other)
    {
        if (reached || monster == null || monster.Health > 0 || monster.gameObject.activeSelf ||
            !other.TryGetComponent(out WoodlandPlayer traveler)) return;

        traveler.SetCheckpoint(respawnPosition);
        reached = true;
        cutscene.Play(traveler);
    }
}
