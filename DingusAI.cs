using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DingusAI : MonoBehaviour
{
    public static DingusAI Instance { get; private set; }

    [Header("Ссылки на системы")]
    public DingusDialogueUI dialogueUI;
    public Transform playerTransform;
    public PlayerInventory playerInventory;
    public OxygenSystem oxygenSystem;

    [Header("Иконки состояний Дингуса (Инспектор)")]
    public Sprite calmIcon;
    public Sprite worriedIcon;
    public Sprite encouragingIcon;
    public Sprite proudIcon;
    public Sprite lonelyIcon;
    public Sprite playfulIcon;

    [Header("Анти-спам и частота диалогов (Инспектор)")]
    [Tooltip("Минимальная пауза тишины (сек) после закрытия диалога перед новой обычной репликой")]
    public float globalDialogueCooldown = 15f;
    [Tooltip("Как часто (сек) Дингус может комментировать проценты кислорода, чтобы не спамить на каждом пороге")]
    public float oxygenWarningCooldown = 75f;
    [Tooltip("Шанс (0.5 = 50%), что Дингус прокомментирует неопасные пороги кислорода (60%, 50%, 40%)")]
    [Range(0f, 1f)] public float nonCriticalOxygenChance = 0.5f;
    [Tooltip("Как часто (сек) Дингус здоровается, когда игрок проходит мимо него на базе")]
    public float greetingCooldown = 120f;
    [Tooltip("Как часто (сек) Дингус комментирует повторную добычу уже известной руды")]
    public float repeatFindCooldown = 120f;

    [Header("Настройки взаимодействия и таймеров")]
    [Tooltip("Радиус вокруг Дингуса для приветствий (Блок G)")]
    public float greetingRadius = 4.5f;
    [Tooltip("Шанс срабатывания случайных блоков G, H, I (0.5 = 50%)")]
    [Range(0f, 1f)] public float randomDialogueChance = 0.5f;
    [Tooltip("Перезарядка разговора на E в секундах (600 сек = 10 минут)")]
    public float talkECooldown = 600f;
    [Tooltip("Как часто Дингус пытается сказать фоновый монолог (сек)")]
    public float monologueCheckInterval = 40f;
    [Tooltip("Сколько секунд тишины нужно перед фоновым монологом (сек)")]
    public float monologueSilence = 10f;
    [Tooltip("Сколько секунд стоять в начале игры для реплики A4")]
    public float startAfkThreshold = 20f;
    [Tooltip("Сколько секунд без находок для подсказки C9 и очков Подбадривания")]
    public float noFindThreshold = 150f;

    [Header("Настройка руд и материалов (как в CollectibleItem.itemName)")]
    [Tooltip("Названия редких материалов (для G4, Подбадривания и Гордости)")]
    public List<string> rareMaterialNames = new List<string> { "Флюорит", "Кристаллит", "Радужный кристалл" };
    [Tooltip("Все 7-8 материалов, нужных для ракеты (для D2, O4, O5, E8, E9)")]
    public List<string> rocketMaterialNames = new List<string> { "Верделит", "Водяной лёд", "Цитрин", "Флюорит", "Кристаллит", "Радужный кристалл", "Магнетит" };

    [Space(5)]
    public string magnetiteName = "Магнетит";
    public string verdeliteName = "Верделит";
    public string waterIceName = "Водяной лёд";
    public string citrineName = "Цитрин";
    public string fluoriteName = "Флюорит";
    public string crystalliteName = "Кристаллит";
    public string rainbowCrystalName = "Радужный кристалл";

    [Header("Текущее состояние AI (Отладка в Инспекторе)")]
    [SerializeField] private DingusMood currentMood = DingusMood.Calm;
    [SerializeField] private OxygenDisciplineMode disciplineMode = OxygenDisciplineMode.Normal;
    [SerializeField] private bool disciplineActivated = false;
    [SerializeField] private int scoreCalm, scoreWorried, scoreEncouraging, scoreProud, scoreLonely, scorePlayful;

    [Header("База всех диалогов Дингуса (Редактируемая)")]
    public DingusDialogueDatabase dialogues = new DingusDialogueDatabase();

    private float currentMoodHoldTimer = 0f;
    private float moodDecayTimer = 0f;
    private float moodEvalTimer = 0f;
    private float monologueTimer = 0f;
    private float lastTalkETime = -9999f;
    private float lastGreetingTime = -9999f;
    private float lastOxygenWarningTime = -9999f;
    private float lastCriticalOxygenTime = -9999f;
    private float lastRepeatFindTime = -9999f;

    private Vector3 lastPlayerPos;
    private float playerStillTimer = 0f;
    private float totalMovedDistance = 0f;
    private bool a3Triggered = false;
    private bool hasEnteredDome = false;
    private bool wasPlayerInGreetingRadius = false;

    private float timeSinceLastFind = 0f;
    private float lastRareFindTime = -9999f;
    private float lastUpgradeTime = -9999f;
    private HashSet<string> discoveredItems = new HashSet<string>();
    private HashSet<string> discoveredRocketItems = new HashSet<string>();

    private float hoardingTimer = 0f;
    private bool o1Triggered = false;
    private bool anyPurchaseMade = false;
    private int rocketSellAttemptCount = 0;

    private bool isPlayerInsideBase = true;
    private float timeOutsideBase = 0f;
    private float minOxygenThisTrip = 100f;
    private int qualifyingTripsUnder40 = 0;
    private List<float> last3Returns = new List<float>();
    private List<bool> last3Faints = new List<bool>();
    private int consecutiveFaints = 0;
    private int consecutiveReturnsOver30 = 0;
    private int consecutiveReturnsOver40 = 0;
    private float lastOxygenPercent = 100f;
    private HashSet<int> triggeredThresholdsThisTrip = new HashSet<int>();

    private Queue<float> jumpTimestamps = new Queue<float>();
    private int jumpReactionCount = 0;
    private float lastJumpReactionTime = -999f;

    [ContextMenu("Сбросить тексты диалогов по умолчанию")]
    private void Reset()
    {
        dialogues = new DingusDialogueDatabase();
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (playerTransform != null)
            lastPlayerPos = playerTransform.position;

        PlayLine(dialogues.A1, isPriority: true);
    }

    private void Update()
    {
        if (playerTransform == null || dialogueUI == null) return;

        UpdatePlayerMovementAndAfk();
        UpdateTimers();
        UpdateGreetingRadius();
        UpdateMoodFSM();
    }

    private void UpdatePlayerMovementAndAfk()
    {
        float dist = Vector3.Distance(playerTransform.position, lastPlayerPos);
        if (dist > 0.02f)
        {
            totalMovedDistance += dist;
            playerStillTimer = 0f;

            if (dialogues.A1.hasPlayed && !dialogues.A2.hasPlayed && totalMovedDistance >= 1.5f)
            {
                PlayLine(dialogues.A2, isPriority: true);
            }
            else if (dialogues.A2.hasPlayed && !dialogues.A3.hasPlayed && !a3Triggered && totalMovedDistance >= 8f && !hasEnteredDome)
            {
                a3Triggered = true;
                PlayLine(dialogues.A3, isPriority: true);
            }
        }
        else
        {
            playerStillTimer += Time.deltaTime;

            if (dialogues.A1.hasPlayed && !dialogues.A4.hasPlayed && !hasEnteredDome && playerStillTimer >= startAfkThreshold)
            {
                PlayLine(dialogues.A4, isPriority: true);
            }
        }
        lastPlayerPos = playerTransform.position;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpTimestamps.Enqueue(Time.time);
            while (jumpTimestamps.Count > 0 && Time.time - jumpTimestamps.Peek() > 20f)
                jumpTimestamps.Dequeue();

            if (jumpTimestamps.Count >= 10 && Time.time - lastJumpReactionTime > 45f)
            {
                lastJumpReactionTime = Time.time;
                jumpReactionCount++;
                if (jumpReactionCount == 1) PlayLine(dialogues.NF4, isPriority: false);
                else PlayLine(dialogues.NF5, isPriority: false);
            }
        }
    }

    private void UpdateTimers()
    {
        if (!isPlayerInsideBase)
        {
            timeOutsideBase += Time.deltaTime;
            timeSinceLastFind += Time.deltaTime;

            if (timeSinceLastFind >= noFindThreshold)
            {
                timeSinceLastFind = 0f;
                PlayLine(dialogues.C9, isPriority: false);
            }
        }

        if (playerInventory != null && playerInventory.currentMoney > 500)
        {
            hoardingTimer += Time.deltaTime;
            if (!o1Triggered && hoardingTimer >= 600f)
            {
                o1Triggered = true;
                hoardingTimer = 0f;
                string formatted = dialogues.O1.text.Replace("{n}", playerInventory.currentMoney.ToString());
                EnqueueCustom("O1", formatted, GetMoodIcon(currentMood), dialogues.O1.duration, false, false);
            }
            else if (o1Triggered && hoardingTimer >= 600f)
            {
                hoardingTimer = 0f;
                PlayLine(dialogues.O2, isPriority: false);
            }
        }

        monologueTimer += Time.deltaTime;
        if (monologueTimer >= monologueCheckInterval)
        {
            monologueTimer = 0f;
            TryPlayAmbientMonologue();
        }
    }

    private void UpdateGreetingRadius()
    {
        float distToDingus = Vector3.Distance(transform.position, playerTransform.position);
        bool inRadius = distToDingus <= greetingRadius;

        if (inRadius && !wasPlayerInGreetingRadius)
        {
            if (Time.time - lastGreetingTime >= greetingCooldown)
            {
                if (!dialogues.G1.hasPlayed)
                {
                    lastGreetingTime = Time.time;
                    PlayLine(dialogues.G1, isPriority: false);
                }
                else if (Random.value <= randomDialogueChance)
                {
                    lastGreetingTime = Time.time;
                    TriggerContextualGreeting();
                }
            }
        }
        wasPlayerInGreetingRadius = inRadius;
    }

    private void TriggerContextualGreeting()
    {
        List<DialogueLine> candidates = new List<DialogueLine>();

        if (minOxygenThisTrip < 10f) candidates.Add(dialogues.G6);
        if (Time.time - lastRareFindTime <= 180f) candidates.Add(dialogues.G4);
        if (playerInventory != null && playerInventory.currentMoney > 500) candidates.Add(dialogues.G2);
        if (playerInventory != null && playerInventory.currentMoney < 20) candidates.Add(dialogues.G3);

        if (candidates.Count > 0)
        {
            PlayLine(candidates[Random.Range(0, candidates.Count)], isPriority: false);
        }
    }

    public void InteractWithPlayer()
    {
        if (dialogueUI.IsPlayingAmbientMonologue)
        {
            dialogueUI.InterruptMonologueAndPlay(new QueuedDialogue
            {
                id = dialogues.G5.id,
                text = dialogues.G5.text,
                portrait = GetMoodIcon(currentMood),
                duration = dialogues.G5.duration,
                isAmbientMonologue = false,
                isPriority = true
            });
            return;
        }

        if (Time.time - lastTalkETime >= talkECooldown)
        {
            lastTalkETime = Time.time;
            if (dialogues.H_Pool.Count > 0 && Random.value <= randomDialogueChance)
            {
                DialogueLine chosen = dialogues.H_Pool[Random.Range(0, dialogues.H_Pool.Count)];
                PlayLine(chosen, isPriority: true);
            }
        }
        else
        {
            Debug.Log("<color=yellow>[DingusAI]</color> Разговор на E на перезарядке (10 мин).");
        }
    }

    private void TryPlayAmbientMonologue()
    {
        if (dialogueUI.IsPlaying || dialogueUI.QueueCount > 0
            || dialogueUI.TimeSinceLastDialogueEnded < monologueSilence)
        {
            monologueTimer = Mathf.Max(0f, monologueCheckInterval - 10f);
            return;
        }
        if (Random.value > randomDialogueChance) return;

        List<DialogueLine> pool = new List<DialogueLine>();

        switch (currentMood)
        {
            case DingusMood.Calm:
                pool.Add(dialogues.NC2);
                pool.Add(dialogues.NC3);
                break;
            case DingusMood.Worried:
                pool.Add(dialogues.NW2);
                pool.Add(dialogues.NW3);
                break;
            case DingusMood.Encouraging:
                pool.Add(dialogues.NU2);
                pool.Add(dialogues.NU3);
                break;
            case DingusMood.Proud:
                pool.Add(dialogues.NP2);
                pool.Add(dialogues.NP3);
                break;
            case DingusMood.Lonely:
                pool.Add(dialogues.NL3);
                pool.Add(dialogues.NL4);
                break;
            case DingusMood.Playful:
                pool.Add(dialogues.NF2_Part1);
                pool.Add(dialogues.NF3);
                break;
        }

        if (isPlayerInsideBase)
        {
            pool.Add(dialogues.I2);
            pool.Add(dialogues.I11);
            if (playerStillTimer >= 15f) pool.Add(dialogues.I1);
            if (Time.time - lastUpgradeTime <= 120f) pool.Add(dialogues.I10);
        }
        else
        {
            pool.Add(dialogues.I8);
            if (timeOutsideBase >= 90f) pool.Add(dialogues.I9);
            if (timeOutsideBase >= 180f) pool.Add(dialogues.I12);
        }

        if (pool.Count == 0) return;

        DialogueLine selected = pool[Random.Range(0, pool.Count)];
        if (selected.id == "NF2_1")
        {
            PlayPlayfulRiddle(dialogues.NF2_Part1, dialogues.NF2_Part2);
        }
        else
        {
            PlayLine(selected, isMonologue: true, isPriority: false);
        }
    }

    public void OnOxygenUpdated(float currentPercent, bool isInside)
    {
        isPlayerInsideBase = isInside;

        if (!isInside && currentPercent < 20f && currentMood != DingusMood.Worried)
        {
            ForceSetMood(DingusMood.Worried, playEntryLine: false);
        }

        if (isInside) return;

        if (currentPercent < minOxygenThisTrip)
            minOxygenThisTrip = currentPercent;

        bool useStrictThresholds = (disciplineActivated && disciplineMode == OxygenDisciplineMode.Strict) || currentMood == DingusMood.Worried;
        bool useRelaxedThresholds = (disciplineActivated && disciplineMode == OxygenDisciplineMode.Relaxed) && currentMood != DingusMood.Worried;

        if (useStrictThresholds)
        {
            CheckThreshold(currentPercent, 60, dialogues.K1, isCritical: false);
            CheckThreshold(currentPercent, 40, dialogues.K2, isCritical: false);
            CheckThreshold(currentPercent, 25, dialogues.K3, isCritical: false);
            CheckThreshold(currentPercent, 15, dialogues.K4, isCritical: true);
        }
        else if (useRelaxedThresholds)
        {
            CheckThreshold(currentPercent, 20, dialogues.K7, isCritical: true);
        }
        else
        {
            CheckThreshold(currentPercent, 50, dialogues.C6, isCritical: false);
            CheckThreshold(currentPercent, 20, dialogues.C7, isCritical: true);
        }

        lastOxygenPercent = currentPercent;
    }

    private void CheckThreshold(float currentPercent, int threshold, DialogueLine line, bool isCritical)
    {
        if (lastOxygenPercent > threshold && currentPercent <= threshold && !triggeredThresholdsThisTrip.Contains(threshold))
        {
            triggeredThresholdsThisTrip.Add(threshold);

            if (isCritical)
            {
                if (Time.time - lastCriticalOxygenTime >= 45f)
                {
                    lastCriticalOxygenTime = Time.time;
                    lastOxygenWarningTime = Time.time;
                    PlayLine(line, isPriority: true);
                }
            }
            else
            {
                if (Time.time - lastOxygenWarningTime >= oxygenWarningCooldown && Random.value <= nonCriticalOxygenChance)
                {
                    lastOxygenWarningTime = Time.time;
                    PlayLine(line, isPriority: false);
                }
            }
        }
    }

    public void OnPlayerReturnedToBase(float remainingOxygenPercent, bool wasEmergencyFaint)
    {
        isPlayerInsideBase = true;
        triggeredThresholdsThisTrip.Clear();

        bool wasWorried = (currentMood == DingusMood.Worried);

        if (remainingOxygenPercent <= 40f || wasEmergencyFaint)
            qualifyingTripsUnder40++;
        else
            qualifyingTripsUnder40 = 0;

        if (!disciplineActivated && qualifyingTripsUnder40 >= 2)
        {
            disciplineActivated = true;
        }

        last3Returns.Add(remainingOxygenPercent);
        if (last3Returns.Count > 3) last3Returns.RemoveAt(0);

        last3Faints.Add(wasEmergencyFaint);
        if (last3Faints.Count > 3) last3Faints.RemoveAt(0);

        DialogueLine returnLineToSay = null;
        bool returnLinePriority = false;

        if (wasEmergencyFaint)
        {
            consecutiveFaints++;
            consecutiveReturnsOver30 = 0;
            consecutiveReturnsOver40 = 0;
            returnLinePriority = true;

            if (consecutiveFaints == 1)
                returnLineToSay = !dialogues.K11.hasPlayed ? dialogues.K11 : dialogues.C8;
            else if (consecutiveFaints >= 2)
                returnLineToSay = (playerInventory != null && playerInventory.currentMoney >= 100) ? dialogues.K13 : dialogues.K12;
        }
        else
        {
            consecutiveFaints = 0;

            if (remainingOxygenPercent >= 40f)
            {
                consecutiveReturnsOver40++;
                consecutiveReturnsOver30++;
                if (consecutiveReturnsOver40 == 3) returnLineToSay = dialogues.K14;
                else if (Random.value <= 0.45f) returnLineToSay = dialogues.K8;
            }
            else if (remainingOxygenPercent >= 15f)
            {
                if (remainingOxygenPercent >= 30f) consecutiveReturnsOver30++;
                else consecutiveReturnsOver30 = 0;

                consecutiveReturnsOver40 = 0;
                if (Random.value <= 0.45f) returnLineToSay = dialogues.K9;
            }
            else if (remainingOxygenPercent < 10f)
            {
                consecutiveReturnsOver30 = 0;
                consecutiveReturnsOver40 = 0;
                returnLineToSay = dialogues.K10;
            }
        }

        if (disciplineActivated)
        {
            DialogueLine modeChangeLine = EvaluateOxygenDiscipline();
            if (modeChangeLine != null)
            {
                returnLineToSay = modeChangeLine;
                returnLinePriority = true;
            }
        }

        if (returnLineToSay == null && timeOutsideBase >= 600f)
        {
            returnLineToSay = dialogues.NL1;
        }
        else if (returnLineToSay == null && wasWorried && Random.value <= 0.6f)
        {
            returnLineToSay = dialogues.NW4;
        }

        if (returnLineToSay != null)
        {
            PlayLine(returnLineToSay, isPriority: returnLinePriority);
        }

        EvaluateAllMoodScores();
        timeOutsideBase = 0f;
        minOxygenThisTrip = 100f;
    }

    private DialogueLine EvaluateOxygenDiscipline()
    {
        float avg = GetAverageLast3Returns();
        bool hadFaintRecently = last3Faints.Contains(true);

        if (disciplineMode == OxygenDisciplineMode.Strict)
        {
            if (consecutiveReturnsOver30 >= 2)
            {
                disciplineMode = OxygenDisciplineMode.Normal;
                return dialogues.K15;
            }
        }
        else
        {
            if (avg < 15f || hadFaintRecently)
            {
                disciplineMode = OxygenDisciplineMode.Strict;
                return dialogues.K5;
            }
            else if (avg >= 40f && !hadFaintRecently && last3Returns.Count >= 3)
            {
                if (disciplineMode != OxygenDisciplineMode.Relaxed)
                {
                    disciplineMode = OxygenDisciplineMode.Relaxed;
                    return dialogues.K6;
                }
            }
            else
            {
                disciplineMode = OxygenDisciplineMode.Normal;
            }
        }
        return null;
    }

    private float GetAverageLast3Returns()
    {
        if (last3Returns.Count == 0) return 100f;
        float sum = 0f;
        foreach (float val in last3Returns) sum += val;
        return sum / last3Returns.Count;
    }

    private void UpdateMoodFSM()
    {
        moodEvalTimer += Time.deltaTime;
        if (moodEvalTimer >= 5f)
        {
            moodEvalTimer = 0f;
            EvaluateAllMoodScores();
        }

        if (currentMood != DingusMood.Calm)
        {
            currentMoodHoldTimer += Time.deltaTime;
            if (currentMoodHoldTimer >= 90f)
            {
                moodDecayTimer += Time.deltaTime;
                if (moodDecayTimer >= 30f)
                {
                    moodDecayTimer = 0f;
                    DecayCurrentMoodScore();
                }
            }
        }
    }

    private void EvaluateAllMoodScores()
    {
        float currentOxy = oxygenSystem != null ? (oxygenSystem.oxygenTime > 0 ? lastOxygenPercent : 100f) : 100f;
        int coins = playerInventory != null ? playerInventory.currentMoney : 0;

        int w = 0;
        if (!isPlayerInsideBase && currentOxy < 25f) w += 50;
        if (last3Faints.Contains(true)) w += 30;
        if (GetAverageLast3Returns() < 15f) w += 20;
        scoreWorried = Mathf.Clamp(w, 0, 100);

        int e = 0;
        if (timeSinceLastFind > 120f) e += 40;
        if (coins < 20 && !anyPurchaseMade) e += 30;
        if (Time.time - lastRareFindTime <= 120f) e += 30;
        scoreEncouraging = Mathf.Clamp(e, 0, 100);

        int p = 0;
        if (Time.time - lastRareFindTime <= 300f) p += 40;
        if (discoveredRocketItems.Count == 4 || discoveredRocketItems.Count >= 7) p += 30;
        if (Time.time - lastUpgradeTime <= 180f) p += 30;
        scoreProud = Mathf.Clamp(p, 0, 100);

        int l = 0;
        if (isPlayerInsideBase && timeOutsideBase >= 120f) l += 50;
        if (isPlayerInsideBase && playerStillTimer > 30f) l += 20;
        scoreLonely = Mathf.Clamp(l, 0, 100);

        int pl = 0;
        if (dialogueUI != null && dialogueUI.SkipRatio < 2f) pl += 40;
        if (isPlayerInsideBase && scoreWorried < 20 && scoreEncouraging < 20 && scoreProud < 20 && scoreLonely < 20) pl += 30;
        if (jumpTimestamps.Count >= 10) pl += 30;
        scorePlayful = Mathf.Clamp(pl, 0, 100);

        scoreCalm = (scoreWorried < 50 && scoreEncouraging < 50 && scoreProud < 50 && scoreLonely < 50 && scorePlayful < 50) ? 50 : 0;

        DingusMood bestMood = DingusMood.Calm;
        int bestScore = 0;

        CheckCandidate(DingusMood.Worried, scoreWorried, ref bestMood, ref bestScore);
        CheckCandidate(DingusMood.Proud, scoreProud, ref bestMood, ref bestScore);
        CheckCandidate(DingusMood.Encouraging, scoreEncouraging, ref bestMood, ref bestScore);
        CheckCandidate(DingusMood.Lonely, scoreLonely, ref bestMood, ref bestScore);
        CheckCandidate(DingusMood.Playful, scorePlayful, ref bestMood, ref bestScore);

        if (bestScore < 50)
        {
            if (currentMood != DingusMood.Calm && currentMoodHoldTimer >= 90f)
                ForceSetMood(DingusMood.Calm, playEntryLine: false);
            return;
        }

        int currentScore = GetScoreForMood(currentMood);
        if (bestMood != currentMood && bestScore >= currentScore + 10)
        {
            ForceSetMood(bestMood, playEntryLine: true);
        }
    }

    private void CheckCandidate(DingusMood candidate, int candidateScore, ref DingusMood bestMood, ref int bestScore)
    {
        if (candidateScore >= 50 && candidateScore > bestScore)
        {
            bestScore = candidateScore;
            bestMood = candidate;
        }
    }

    private int GetScoreForMood(DingusMood mood)
    {
        switch (mood)
        {
            case DingusMood.Worried: return scoreWorried;
            case DingusMood.Proud: return scoreProud;
            case DingusMood.Encouraging: return scoreEncouraging;
            case DingusMood.Lonely: return scoreLonely;
            case DingusMood.Playful: return scorePlayful;
            default: return scoreCalm;
        }
    }

    private void DecayCurrentMoodScore()
    {
        switch (currentMood)
        {
            case DingusMood.Worried: scoreWorried = Mathf.Max(0, scoreWorried - 10); break;
            case DingusMood.Proud: scoreProud = Mathf.Max(0, scoreProud - 10); break;
            case DingusMood.Encouraging: scoreEncouraging = Mathf.Max(0, scoreEncouraging - 10); break;
            case DingusMood.Lonely: scoreLonely = Mathf.Max(0, scoreLonely - 10); break;
            case DingusMood.Playful: scorePlayful = Mathf.Max(0, scorePlayful - 10); break;
        }
        if (GetScoreForMood(currentMood) < 50)
            ForceSetMood(DingusMood.Calm, playEntryLine: false);
    }

    private void ForceSetMood(DingusMood newMood, bool playEntryLine)
    {
        if (currentMood == newMood) return;
        currentMood = newMood;
        currentMoodHoldTimer = 0f;
        moodDecayTimer = 0f;

        if (!playEntryLine) return;

        switch (newMood)
        {
            case DingusMood.Calm: PlayLine(dialogues.NC1, isPriority: false); break;
            case DingusMood.Worried: PlayLine(dialogues.NW1, isPriority: false); break;
            case DingusMood.Encouraging: PlayLine(dialogues.NU1, isPriority: false); break;
            case DingusMood.Proud: PlayLine(dialogues.NP1, isPriority: false); break;
            case DingusMood.Lonely: PlayLine(dialogues.NL2, isPriority: false); break;
            case DingusMood.Playful:
                if (!dialogueUI.IsPlaying && dialogueUI.TimeSinceLastDialogueEnded >= globalDialogueCooldown)
                    PlayPlayfulRiddle(dialogues.NF1_Part1, dialogues.NF1_Part2);
                break;
        }
    }

    private void PlayPlayfulRiddle(DialogueLine question, DialogueLine answer)
    {
        dialogueUI.EnqueueDialogue(new QueuedDialogue
        {
            id = question.id,
            text = question.text,
            portrait = playfulIcon,
            duration = question.duration,
            isPriority = true,
            onComplete = () => StartCoroutine(DelayedLineRoutine(answer, 10f, true))
        });
    }

    public void OnItemCollected(string itemName)
    {
        timeSinceLastFind = 0f;

        if (rareMaterialNames.Contains(itemName))
        {
            lastRareFindTime = Time.time;
        }

        bool isFirstTime = !discoveredItems.Contains(itemName);
        if (isFirstTime)
        {
            discoveredItems.Add(itemName);

            if (itemName == magnetiteName) PlayLine(dialogues.C3, isPriority: true);
            else if (itemName == verdeliteName) { PlayLine(dialogues.C4, isPriority: true); PlayLine(dialogues.E1, isPriority: true); }
            else if (itemName == waterIceName) PlayLine(dialogues.E2, isPriority: true);
            else if (itemName == citrineName) PlayLine(dialogues.E3, isPriority: true);
            else if (itemName == fluoriteName) PlayLine(dialogues.E4, isPriority: true);
            else if (itemName == crystalliteName) PlayLine(dialogues.E5, isPriority: true);
            else if (itemName == rainbowCrystalName) PlayLine(dialogues.E6, isPriority: true);

            if (rocketMaterialNames.Contains(itemName))
            {
                discoveredRocketItems.Add(itemName);
                if (discoveredRocketItems.Count == 4) PlayLine(dialogues.E8, isPriority: true);
                else if (discoveredRocketItems.Count == 6) PlayLine(dialogues.E9, isPriority: true);
            }
        }
        else
        {
            if (Time.time - lastRepeatFindTime >= repeatFindCooldown && Random.value < 0.2f)
            {
                lastRepeatFindTime = Time.time;
                PlayLine(dialogues.E7, isPriority: false);
            }
        }

        EvaluateAllMoodScores();

        if (AyuAI.Instance != null)
            AyuAI.Instance.OnCrystalCollected(itemName);
    }

    public void TriggerAyuLeadDialogue(string text)
    {
        if (dialogueUI == null || string.IsNullOrEmpty(text)) return;
        EnqueueCustom("AYU_LEAD", text, GetMoodIcon(DingusMood.Encouraging), 12f, false, true);
    }

    public void OnToolDugFirstHit()
    {
        PlayLine(dialogues.C2, isPriority: true);
    }

    public void OnFirstSale()
    {
        PlayLine(dialogues.D1, isPriority: true);
    }

    public bool OnAttemptSellRocketMaterial(string itemName)
    {
        if (!rocketMaterialNames.Contains(itemName)) return false;

        rocketSellAttemptCount++;
        if (rocketSellAttemptCount == 1)
        {
            PlayLine(dialogues.D2, isPriority: true);
            return false;
        }
        else if (rocketSellAttemptCount == 2)
        {
            PlayLine(dialogues.O4, isPriority: true);
            return false;
        }
        else
        {
            PlayLine(dialogues.O5, isPriority: true);
            return true;
        }
    }

    public void OnNotEnoughMoney()
    {
        PlayLine(dialogues.D3, isPriority: false);
    }

    public void OnToolUpgraded()
    {
        lastUpgradeTime = Time.time;
        anyPurchaseMade = true;
        PlayLine(dialogues.D4, isPriority: true);
        EvaluateAllMoodScores();
    }

    public void OnOxygenCanisterBought()
    {
        anyPurchaseMade = true;
        PlayLine(dialogues.D5, isPriority: true);
    }

    public void OnAnyPurchaseMade()
    {
        anyPurchaseMade = true;
        if (o1Triggered)
        {
            o1Triggered = false;
            PlayLine(dialogues.O3, isPriority: true);
        }
        hoardingTimer = 0f;
        EvaluateAllMoodScores();
    }

    public void OnMineLevelUnlocked(int level)
    {
        if (level == 2) PlayLine(dialogues.D6, isPriority: true);
        else if (level == 3) PlayLine(dialogues.D7, isPriority: true);
    }

    public void OnZoneEntered(DingusZoneType zone)
    {
        switch (zone)
        {
            case DingusZoneType.BeforeDomeEntrance:
                PlayLine(dialogues.A5, isPriority: true);
                break;
            case DingusZoneType.Dome1Inside:
                hasEnteredDome = true;
                PlayLine(dialogues.A6, isPriority: true);
                PlayLine(dialogues.B1, isPriority: true);
                break;
            case DingusZoneType.BuyTerminal:
                PlayLine(dialogues.B2, isPriority: true);
                break;
            case DingusZoneType.Plants:
                if (!dialogues.B3.hasPlayed)
                {
                    dialogueUI.EnqueueDialogue(new QueuedDialogue
                    {
                        id = dialogues.B3.id,
                        text = dialogues.B3.text,
                        portrait = GetMoodIcon(currentMood),
                        duration = dialogues.B3.duration,
                        isPriority = true,
                        onComplete = () =>
                        {
                            dialogues.B3.hasPlayed = true;
                            dialogueUI.EnqueueDialogue(new QueuedDialogue
                            {
                                id = dialogues.B5.id,
                                text = dialogues.B5.text,
                                portrait = GetMoodIcon(currentMood),
                                duration = dialogues.B5.duration,
                                isPriority = true,
                                onComplete = () =>
                                {
                                    dialogues.B5.hasPlayed = true;
                                    StartCoroutine(DelayedLineRoutine(dialogues.B6, 5f, true));
                                }
                            });
                        }
                    });
                }
                else if (Random.value <= randomDialogueChance)
                {
                    PlayLine(dialogues.I3, isMonologue: true, isPriority: false);
                }
                break;
            case DingusZoneType.Dome2Inside:
                PlayLine(dialogues.C1, isPriority: true);
                break;
            case DingusZoneType.Rocket:
                PlayLine(dialogues.C5, isPriority: true);
                break;
            case DingusZoneType.CameraOrWindow:
                if (Random.value <= randomDialogueChance) PlayLine(dialogues.I4, isMonologue: true, isPriority: false);
                break;
            case DingusZoneType.Decorations:
                if (Random.value <= randomDialogueChance) PlayLine(dialogues.I6, isMonologue: true, isPriority: false);
                break;
        }
    }

    public void PlayLine(DialogueLine line, bool isMonologue = false, bool isPriority = false)
    {
        if (line == null || dialogueUI == null) return;
        if (line.playOnce && line.hasPlayed) return;

        if (!isPriority)
        {
            if (dialogueUI.IsPlaying || dialogueUI.QueueCount > 0) return;
            float needSilence = isMonologue ? monologueSilence : globalDialogueCooldown;
            if (dialogueUI.TimeSinceLastDialogueEnded < needSilence) return;
        }

        if (EnqueueCustom(line.id, line.text, GetMoodIcon(currentMood), line.duration, isMonologue, isPriority))
            line.hasPlayed = true;
    }

    private bool EnqueueCustom(string id, string text, Sprite icon, float duration, bool isMonologue, bool isPriority)
    {
        return dialogueUI.EnqueueDialogue(new QueuedDialogue
        {
            id = id,
            text = text,
            portrait = icon,
            duration = duration,
            isAmbientMonologue = isMonologue,
            isPriority = isPriority
        });
    }

    private IEnumerator DelayedLineRoutine(DialogueLine line, float delay, bool isPriority)
    {
        yield return new WaitForSeconds(delay);
        PlayLine(line, isPriority: isPriority);
    }

    public Sprite GetMoodIcon(DingusMood mood)
    {
        switch (mood)
        {
            case DingusMood.Worried: return worriedIcon != null ? worriedIcon : calmIcon;
            case DingusMood.Encouraging: return encouragingIcon != null ? encouragingIcon : calmIcon;
            case DingusMood.Proud: return proudIcon != null ? proudIcon : calmIcon;
            case DingusMood.Lonely: return lonelyIcon != null ? lonelyIcon : calmIcon;
            case DingusMood.Playful: return playfulIcon != null ? playfulIcon : calmIcon;
            default: return calmIcon;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, greetingRadius);
    }
}
