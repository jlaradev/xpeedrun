using UnityEngine;

public class BossRoomGate : MonoBehaviour
{
    [SerializeField] private BoxCollider2D blockingCollider;
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private SeaportBoss boss;
    [SerializeField] private EnemyPatrol bossGuard;
    [SerializeField] private SeaportRoomCamera roomCamera;
    [SerializeField] private VictoryMenu victoryMenu;
    private SeaportHealthHud healthHud;

    private SeaportAudio audioPlayer;
    private Health bossHealth;
    private Health guardHealth;
    private EnemySpriteAnimator bossAnimator;
    private EnemySpriteAnimator guardAnimator;
    private bool isClosed;
    private bool musicFadeStarted;
    private bool bossDeathAnimationFinished;
    private bool guardDeathAnimationFinished;
    private bool victoryShown;

    public void Configure(BoxCollider2D blocker, SpriteRenderer renderer, SeaportBoss encounterBoss,
        EnemyPatrol encounterGuard, SeaportRoomCamera cameraController, SeaportHealthHud encounterHud,
        VictoryMenu encounterVictoryMenu)
    {
        UnsubscribeFromDefeatEvents();
        blockingCollider = blocker;
        doorRenderer = renderer;
        boss = encounterBoss;
        bossGuard = encounterGuard;
        roomCamera = cameraController;
        healthHud = encounterHud;
        victoryMenu = encounterVictoryMenu;
        audioPlayer = GetComponent<SeaportAudio>();
        audioPlayer?.StartMainRoomMusic();
        bossHealth = boss != null ? boss.GetComponent<Health>() : null;
        guardHealth = bossGuard != null ? bossGuard.GetComponent<Health>() : null;
        boss?.GetComponent<MedkitDrop>()?.ConfigureBossDrop(guardHealth);
        bossGuard?.GetComponent<MedkitDrop>()?.ConfigureBossDrop(bossHealth);
        bossAnimator = boss != null ? boss.GetComponent<EnemySpriteAnimator>() : null;
        guardAnimator = bossGuard != null ? bossGuard.GetComponent<EnemySpriteAnimator>() : null;
        if (bossHealth != null)
        {
            bossHealth.Died += HandleBossDefeated;
        }

        if (boss != null)
        {
            boss.PlayerDetected += HandleBossPlayerDetected;
        }

        if (guardHealth != null)
        {
            guardHealth.Died += HandleGuardDefeated;
        }

        if (bossAnimator != null)
        {
            bossAnimator.DeathAnimationFinished += HandleBossDeathAnimationFinished;
        }

        if (guardAnimator != null)
        {
            guardAnimator.DeathAnimationFinished += HandleGuardDeathAnimationFinished;
        }

        if (blockingCollider != null)
        {
            blockingCollider.enabled = false;
        }

        if (doorRenderer != null)
        {
            doorRenderer.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCloseBehindPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCloseBehindPlayer(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (isClosed || other.GetComponentInParent<PlayerLocomotion>() == null)
        {
            return;
        }

        TryCloseBehindPlayer(other);
        if (!isClosed && other.bounds.center.x < transform.position.x)
        {
            musicFadeStarted = false;
            audioPlayer?.RestoreMainRoomMusicVolume();
        }
    }

    private void TryCloseBehindPlayer(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerLocomotion>();
        if (isClosed || player == null)
        {
            return;
        }

        if (!musicFadeStarted)
        {
            musicFadeStarted = true;
            audioPlayer?.FadeMainRoomMusicForBossRoom();
        }

        var blockingBounds = GetBlockingBounds();
        if (other.bounds.center.x <= blockingBounds.max.x + other.bounds.extents.x ||
            !IsPlayerClearOfDoor(player, blockingBounds))
        {
            return;
        }

        isClosed = true;
        audioPlayer?.PlayDoorClose();
        if (blockingCollider != null)
        {
            blockingCollider.enabled = true;
        }

        if (doorRenderer != null)
        {
            doorRenderer.enabled = true;
        }

        roomCamera?.SetBossRoom(true);
        healthHud?.ShowEncounterBars();
        boss?.ActivateEncounter();
        bossGuard?.SetMovementActive(true);
    }

    private bool IsPlayerClearOfDoor(PlayerLocomotion player, Bounds blockingBounds)
    {
        if (blockingCollider == null)
        {
            return true;
        }

        blockingBounds.Expand(0.2f);
        var playerColliders = player.GetComponentsInChildren<Collider2D>();
        foreach (var playerCollider in playerColliders)
        {
            if (playerCollider.enabled && playerCollider.gameObject.activeInHierarchy &&
                blockingBounds.Intersects(playerCollider.bounds))
            {
                return false;
            }
        }

        return true;
    }

    private Bounds GetBlockingBounds()
    {
        if (blockingCollider == null)
        {
            return new Bounds(transform.position, Vector3.zero);
        }

        var halfSize = blockingCollider.size * 0.5f;
        var colliderTransform = blockingCollider.transform;
        var center = colliderTransform.TransformPoint(blockingCollider.offset);
        var horizontalAxis = colliderTransform.TransformVector(new Vector3(halfSize.x, 0f, 0f));
        var verticalAxis = colliderTransform.TransformVector(new Vector3(0f, halfSize.y, 0f));
        var extents = new Vector3(
            Mathf.Abs(horizontalAxis.x) + Mathf.Abs(verticalAxis.x),
            Mathf.Abs(horizontalAxis.y) + Mathf.Abs(verticalAxis.y),
            0f);
        return new Bounds(center, extents * 2f);
    }

    private void HandleBossDefeated()
    {
        bossGuard?.EnrageAfterBossDefeated();
    }

    private void HandleBossPlayerDetected()
    {
        audioPlayer?.StartBossRoomMusic();
    }

    private void HandleGuardDefeated()
    {
        boss?.NotifyGuardDefeated();
    }

    private void HandleBossDeathAnimationFinished()
    {
        bossDeathAnimationFinished = true;
        TryShowVictory();
    }

    private void HandleGuardDeathAnimationFinished()
    {
        guardDeathAnimationFinished = true;
        TryShowVictory();
    }

    private void TryShowVictory()
    {
        if (victoryShown || !bossDeathAnimationFinished || !guardDeathAnimationFinished)
        {
            return;
        }

        victoryShown = true;
        if (victoryMenu != null && victoryMenu.Show())
        {
            audioPlayer?.StartVictoryMusic();
        }
    }

    private void OnDisable()
    {
        UnsubscribeFromDefeatEvents();
    }

    private void UnsubscribeFromDefeatEvents()
    {
        if (boss != null)
        {
            boss.PlayerDetected -= HandleBossPlayerDetected;
        }

        if (bossHealth != null)
        {
            bossHealth.Died -= HandleBossDefeated;
        }

        if (guardHealth != null)
        {
            guardHealth.Died -= HandleGuardDefeated;
        }

        if (bossAnimator != null)
        {
            bossAnimator.DeathAnimationFinished -= HandleBossDeathAnimationFinished;
        }

        if (guardAnimator != null)
        {
            guardAnimator.DeathAnimationFinished -= HandleGuardDeathAnimationFinished;
        }
    }
}