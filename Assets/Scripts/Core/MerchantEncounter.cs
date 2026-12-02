using UnityEngine;
using KnightsJn.Enemies;
using KnightsJn.Player;
using KnightsJn.UI;

namespace KnightsJn.Core
{
    /// <summary>
    /// Orchestrates the Forest tutorial encounter:
    /// 1. Player approaches the villager under attack -> shows the combat hint & activates Goblins.
    /// 2. After all Goblins are defeated -> spawns the Elite Orc.
    /// 3. After Elite Orc is defeated -> plays the villager's dialogue & unlocks the portal to the Dragon Boss.
    /// </summary>
    public class MerchantEncounter : MonoBehaviour
    {
        [Header("Encounter Participants")]
        [SerializeField] private GoblinEnemy[] goblins;
        [SerializeField] private OrcElite orcElite;
        [SerializeField] private Transform merchantTransform;
        [SerializeField] private float merchantApproachRadius = 2.8f;
        [SerializeField] private GameObject merchantCallout;
        [SerializeField] private ScenePortal bossPortal;

        [Header("UI References")]
        [SerializeField] private TutorialBannerUI tutorialBanner;
        [SerializeField] private DialogueUI dialogueUI;

        [Header("Pre-Wave Dialogues")]
        [SerializeField] private DialogueLine[] goblinIntroDialogue = new DialogueLine[]
        {
            new DialogueLine { speaker = "Villager", text = "Help! These goblins ambushed me!" },
            new DialogueLine { speaker = "Goblins", text = "..." }
        };

        [SerializeField] private DialogueLine[] orcIntroDialogue = new DialogueLine[]
        {
            new DialogueLine { speaker = "Villager", text = "Watch out! Their massive Orc leader just stepped out!" },
            new DialogueLine { speaker = "Orc Elite", text = "GRAAAH! You crushed my goblins? Taste my mace!" }
        };

        [Header("Messages")]
        [SerializeField] private string combatHintMessage = "Left Click: Attack   |   Space: Dash";
        [SerializeField] private string paladinCombatHintMessage = "Left Click: Attack   |   Hold Space: Block";
        [SerializeField] private float combatHintDuration = 6f;
        [SerializeField] private string merchantSpeakerName = "Villager";
        [TextArea(2, 4)]
        [SerializeField] private string[] postBattleDialogue = new string[]
        {
            "Thank you so much! You look quite strong, traveler...",
            "Actually, there is an urgent quest to defeat the Dragon beyond this forest.",
            "Please take this path to its lair and stop it before it reaches the village!"
        };

        private bool _encounterStarted;
        private bool _waitingForMerchantApproach;
        private bool _orcSpawned;
        private int _remainingGoblins;
        private KnightController _knight;
        private Transform _playerTransform;
        private VillagerSpriteAnimator _villagerAnimator;

        private void Start()
        {
            if (merchantTransform == null && merchantCallout != null && merchantCallout.transform.parent != null)
            {
                merchantTransform = merchantCallout.transform.parent;
            }
            if (merchantTransform != null)
            {
                _villagerAnimator = merchantTransform.GetComponent<VillagerSpriteAnimator>();
            }

            if (orcElite != null)
            {
                orcElite.gameObject.SetActive(false);
            }

            if (merchantCallout != null)
            {
                merchantCallout.SetActive(false);
            }

            if (bossPortal != null)
            {
                bossPortal.SetLocked(true);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_encounterStarted || !other.CompareTag("Player"))
            {
                return;
            }

            _encounterStarted = true;
            _playerTransform = other.transform;
            _knight = other.GetComponent<KnightController>();
            StartGoblinWave(other.transform);
        }

        private void Update()
        {
            if (!_waitingForMerchantApproach || _orcSpawned || _playerTransform == null)
            {
                return;
            }

            Vector3 checkPos = merchantTransform != null ? merchantTransform.position : transform.position;
            if (Vector2.Distance(_playerTransform.position, checkPos) <= merchantApproachRadius)
            {
                _waitingForMerchantApproach = false;
                TriggerOrcIntroDialogue();
            }
        }

        private void StartGoblinWave(Transform playerTransform)
        {
            if (merchantCallout != null)
            {
                merchantCallout.SetActive(true);
            }

            if (dialogueUI != null && goblinIntroDialogue != null && goblinIntroDialogue.Length > 0)
            {
                dialogueUI.StartDialogue(
                    goblinIntroDialogue,
                    _knight,
                    () =>
                    {
                        _villagerAnimator?.SetTalking(false);
                        BeginGoblinCombat();
                    },
                    lineIndex => SetVillagerTalkingForLine(goblinIntroDialogue, lineIndex));
            }
            else
            {
                BeginGoblinCombat();
            }
        }

        private void BeginGoblinCombat()
        {
            if (tutorialBanner != null)
            {
                CharacterData selected = GameSession.GetSelectedCharacter();
                string hint = (selected != null && selected.canBlockWithSpace)
                    ? paladinCombatHintMessage
                    : combatHintMessage;
                tutorialBanner.ShowBanner(hint, combatHintDuration);
            }

            _remainingGoblins = 0;
            Transform playerTransform = _playerTransform != null
                ? _playerTransform
                : (_knight != null ? _knight.transform : null);
            foreach (GoblinEnemy goblin in goblins)
            {
                if (goblin == null) continue;

                _remainingGoblins++;
                Health goblinHealth = goblin.GetComponent<Health>();
                if (goblinHealth != null)
                {
                    goblinHealth.OnDied += HandleGoblinDied;
                }

                if (playerTransform != null)
                {
                    goblin.Activate(playerTransform);
                }
            }

            if (_remainingGoblins == 0)
            {
                TriggerOrcIntroDialogue();
            }
        }

        private void HandleGoblinDied()
        {
            _remainingGoblins--;
            if (_remainingGoblins <= 0 && !_orcSpawned)
            {
                if (merchantTransform != null)
                {
                    _waitingForMerchantApproach = true;
                    if (tutorialBanner != null)
                    {
                        tutorialBanner.ShowBanner("Check on the Villager", 4.5f);
                    }
                }
                else
                {
                    TriggerOrcIntroDialogue();
                }
            }
        }

        private void TriggerOrcIntroDialogue()
        {
            _orcSpawned = true;
            if (orcElite == null)
            {
                CompleteEncounter();
                return;
            }

            if (dialogueUI != null && orcIntroDialogue != null && orcIntroDialogue.Length > 0)
            {
                int revealLineIndex = Mathf.Min(1, orcIntroDialogue.Length - 1);
                dialogueUI.StartDialogue(
                    orcIntroDialogue,
                    _knight,
                    () =>
                    {
                        _villagerAnimator?.SetTalking(false);
                        ActivateOrcCombat();
                    },
                    lineIndex =>
                    {
                        SetVillagerTalkingForLine(orcIntroDialogue, lineIndex);
                        if (lineIndex >= revealLineIndex && !orcElite.gameObject.activeSelf)
                        {
                            RevealOrcOnScreen();
                        }
                    });
            }
            else
            {
                RevealOrcOnScreen();
                ActivateOrcCombat();
            }
        }

        private void RevealOrcOnScreen()
        {
            if (orcElite == null) return;

            orcElite.gameObject.SetActive(true);
            Health orcHealth = orcElite.GetComponent<Health>();
            if (orcHealth != null)
            {
                orcHealth.OnDied -= HandleOrcDied;
                orcHealth.OnDied += HandleOrcDied;
            }

            HitFeedbackFX.SpawnHitSparks(orcElite.transform.position, new Color(1f, 0.45f, 0.15f), 10);
            if (Camera.main != null && Camera.main.TryGetComponent<CameraFollow2D>(out CameraFollow2D cam))
            {
                cam.Shake(0.18f, 0.16f);
            }
        }

        private void ActivateOrcCombat()
        {
            if (orcElite != null && _playerTransform != null)
            {
                orcElite.Activate(_playerTransform);
            }
        }

        private void HandleOrcDied()
        {
            CompleteEncounter();
        }

        private void CompleteEncounter()
        {
            if (merchantCallout != null)
            {
                merchantCallout.SetActive(false);
            }

            if (dialogueUI != null)
            {
                _villagerAnimator?.SetTalking(true);
                dialogueUI.StartDialogue(merchantSpeakerName, postBattleDialogue, _knight, () =>
                {
                    _villagerAnimator?.SetTalking(false);
                    UnlockBossPortal();
                });
            }
            else
            {
                UnlockBossPortal();
            }
        }

        private void UnlockBossPortal()
        {
            if (bossPortal != null)
            {
                bossPortal.SetLocked(false);
            }
        }

        private void SetVillagerTalkingForLine(DialogueLine[] lines, int lineIndex)
        {
            bool villagerIsSpeaking = lines != null &&
                                      lineIndex >= 0 && lineIndex < lines.Length &&
                                      string.Equals(lines[lineIndex].speaker, "Villager", System.StringComparison.OrdinalIgnoreCase);
            _villagerAnimator?.SetTalking(villagerIsSpeaking);
        }
    }
}
