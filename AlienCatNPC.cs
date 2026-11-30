using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(AudioSource))]
public class AlienCatNPC : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Если пусто - найдётся по тегу Player")]
    public Transform player;
    [Tooltip("Модель, которая крутится. Если пусто - крутится сам объект")]
    public Transform visual;
    [Tooltip("Слои препятствий для проверки видимости игрока (можно оставить Nothing)")]
    public LayerMask obstacleMask;
    [Tooltip("Если модель смотрит не туда, куда бежит - подкрути (например 90, -90, 180)")]
    public float modelYawOffset = 0f;

    [Header("Посадка на землю")]
    [Tooltip("Один раз при старте опускает/поднимает модель так, чтобы её низ стоял на NavMesh (платформе)")]
    public bool snapModelToGround = true;
    [Tooltip("Доп. смещение после посадки в метрах (+ выше, - ниже)")]
    public float groundOffset = 0f;

    [Header("Скорости")]
    public float wanderSpeed = 2f;
    public float fleeSpeed = 6.5f;
    public float approachSpeed = 3.2f;
    public float turnSpeed = 360f;
    public float spinSpeed = 540f;

    [Header("Блуждание")]
    public float wanderRadius = 25f;
    public Vector2 idleTime = new Vector2(1.5f, 5f);
    [Range(0f, 1f)] public float spinChanceOnIdle = 0.5f;
    public Vector2 spinDuration = new Vector2(0.8f, 2.5f);

    [Header("Восприятие игрока")]
    public float detectionRadius = 14f;
    public float eyeHeight = 0.5f;

    [Header("Доверие")]
    [Range(0f, 1f)] public float trust = 0f;
    [Range(0f, 1f)] public float cautiousThreshold = 0.3f;
    [Range(0f, 1f)] public float friendlyThreshold = 0.75f;
    [Tooltip("Прирост доверия в секунду, пока кот видит игрока и не пугается")]
    public float trustGainPerSecond = 0.02f;
    [Tooltip("Множитель прироста, если игрок стоит спокойно / идёт медленно")]
    public float calmPlayerBonus = 2f;
    public float calmPlayerSpeed = 1.5f;
    [Tooltip("Штраф доверия, если кота спугнули (подошли слишком близко / резко)")]
    public float startlePenalty = 0.06f;
    [Tooltip("Скорость игрока, выше которой кот пугается вблизи")]
    public float scaryPlayerSpeed = 6f;
    [Tooltip("Когда доверие достигло уровня Friendly, оно фиксируется навсегда: кот больше не боится и не убегает")]
    public bool lockTrustWhenFriendly = true;

    [Header("Дистанции (от большого доверия к малому - Lerp)")]
    public float personalSpaceMax = 6f;
    public float personalSpaceMin = 1f;
    public float comfortDistMax = 10f;
    public float comfortDistMin = 1.6f;
    public float orbitRadius = 1.8f;
    public float orbitSpeed = 70f;

    [Header("Побег")]
    public float fleeDistance = 14f;
    public float fleeMinTime = 1.5f;
    public float fleeCooldownBeforeReturn = 3f;

    [Header("Звуки (у каждого кота случайная высота тона)")]
    public AudioClip[] idleSounds;
    public AudioClip[] scaredSounds;
    public AudioClip[] curiousSounds;
    public AudioClip[] happySounds;
    public Vector2 soundInterval = new Vector2(2f, 6f);
    public Vector2 pitchRange = new Vector2(0.7f, 1.5f);

    [Header("Плавность звуков")]
    [Range(0f, 1f)] public float soundVolume = 1f;
    [Tooltip("Время плавного появления каждого звука")]
    [Min(0f)] public float soundFadeInTime = 0.3f;
    [Tooltip("Время плавного затухания звука перед концом или при смене состояния")]
    [Min(0f)] public float soundFadeOutTime = 1.5f;

    enum State { Idle, Wander, Flee, Watch, Approach, Play }
    State state = State.Idle;

    NavMeshAgent agent;
    AudioSource audioSrc;
    AudioSource audioSrc2;
    AudioSource[] soundSources;
    bool[] fadingOut = new bool[2];
    float[] fadeOutTimer = new float[2];
    float[] fadeOutStartVolume = new float[2];
    int activeSoundIndex = 0;
    Vector3 home;

    float stateTimer;
    float soundTimer;
    float spinTimeLeft;
    float facingY;
    float startYaw;
    Quaternion baseRotation;
    float orbitAngle;
    float fleeCooldown;
    bool trustLocked;

    Vector3 lastPlayerPos;
    float playerSpeed;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSrc = GetComponent<AudioSource>();
        audioSrc2 = gameObject.AddComponent<AudioSource>();
        soundSources = new AudioSource[] { audioSrc, audioSrc2 };

        for (int i = 0; i < soundSources.Length; i++)
        {
            soundSources[i].playOnAwake = false;
            soundSources[i].loop = false;
            soundSources[i].spatialBlend = 1f;
            soundSources[i].volume = 0f;
        }

        audioSrc.pitch = Random.Range(pitchRange.x, pitchRange.y);
        agent.updateRotation = false;
        if (visual == null) visual = transform;
        baseRotation = visual.rotation;
        startYaw = transform.eulerAngles.y;
        facingY = startYaw;
        home = transform.position;
        soundTimer = Random.Range(soundInterval.x, soundInterval.y);
    }

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (player != null) lastPlayerPos = player.position;
        if (snapModelToGround) SnapModelToGround();
        EnterIdle();
    }

    void Update()
    {
        UpdateSoundFades();
        if (player == null) return;

        TrackPlayerSpeed();
        fleeCooldown -= Time.deltaTime;
        stateTimer -= Time.deltaTime;

        float dist = Vector3.Distance(transform.position, player.position);
        bool sees = CanSeePlayer(dist);

        UpdateTrust(sees, dist);

        switch (state)
        {
            case State.Idle: UpdateIdle(sees, dist); break;
            case State.Wander: UpdateWander(sees, dist); break;
            case State.Flee: UpdateFlee(sees, dist); break;
            case State.Watch: UpdateWatch(sees, dist); break;
            case State.Approach: UpdateApproach(sees, dist); break;
            case State.Play: UpdatePlay(sees, dist); break;
        }

        UpdateSounds();
        UpdateRotation(dist);
    }

    void SnapModelToGround()
    {
        Bounds bounds = new Bounds();
        bool found = false;
        foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!found) return;

        float groundY = transform.position.y - agent.baseOffset;
        float delta = groundY + groundOffset - bounds.min.y;

        if (visual != transform)
        {
            visual.position += Vector3.up * delta;
        }
        else
        {
            float scaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            agent.baseOffset += delta / scaleY;
        }
    }

    void TrackPlayerSpeed()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        playerSpeed = Vector3.Distance(player.position, lastPlayerPos) / dt;
        lastPlayerPos = player.position;
    }

    bool CanSeePlayer(float dist)
    {
        if (dist > detectionRadius) return false;
        if (obstacleMask.value == 0) return true;
        Vector3 from = transform.position + Vector3.up * eyeHeight;
        Vector3 to = player.position + Vector3.up * eyeHeight;
        return !Physics.Linecast(from, to, obstacleMask);
    }

    float PersonalSpace() { return Mathf.Lerp(personalSpaceMax, personalSpaceMin, trust); }
    float ComfortDist() { return Mathf.Lerp(comfortDistMax, comfortDistMin, trust); }
    bool IsSkittish() { return trust < cautiousThreshold; }
    bool IsFriendly() { return trust >= friendlyThreshold; }

    void UpdateTrust(bool sees, float dist)
    {
        if (lockTrustWhenFriendly && !trustLocked && trust >= friendlyThreshold)
        {
            trustLocked = true;
            fleeCooldown = 0f;
            if (state == State.Flee) EnterIdle();
        }

        if (sees && state != State.Flee)
        {
            float gain = trustGainPerSecond;
            if (playerSpeed < calmPlayerSpeed) gain *= calmPlayerBonus;
            trust = Mathf.Clamp01(trust + gain * Time.deltaTime);
        }
        else if (sees && state == State.Flee && dist > detectionRadius * 0.7f)
        {
            trust = Mathf.Clamp01(trust + trustGainPerSecond * 0.5f * Time.deltaTime);
        }
    }

    void Startle()
    {
        if (trustLocked) return;
        trust = Mathf.Clamp01(trust - startlePenalty);
        EnterFlee();
    }

    void EnterIdle()
    {
        state = State.Idle;
        agent.isStopped = true;
        stateTimer = Random.Range(idleTime.x, idleTime.y);
        if (Random.value < spinChanceOnIdle)
            spinTimeLeft = Random.Range(spinDuration.x, spinDuration.y);
    }

    void EnterWander()
    {
        state = State.Wander;
        agent.isStopped = false;
        agent.speed = wanderSpeed;
        if (!TrySetDestination(RandomPointAround(home, wanderRadius))) EnterIdle();
    }

    void EnterFlee()
    {
        state = State.Flee;
        stateTimer = fleeMinTime;
        fleeCooldown = fleeCooldownBeforeReturn;
        spinTimeLeft = 0f;
        agent.isStopped = false;
        agent.speed = fleeSpeed;
        PickFleePoint();
        PlayRandom(scaredSounds, true);
    }

    void EnterWatch() { state = State.Watch; agent.isStopped = true; spinTimeLeft = 0f; }

    void EnterApproach()
    {
        state = State.Approach;
        agent.isStopped = false;
        agent.speed = approachSpeed;
    }

    void EnterPlay()
    {
        state = State.Play;
        agent.isStopped = false;
        agent.speed = approachSpeed * 1.3f;
        orbitAngle = Random.Range(0f, 360f);
        PlayRandom(happySounds, true);
    }

    void UpdateIdle(bool sees, float dist)
    {
        if (ReactToPlayer(sees, dist)) return;
        if (stateTimer <= 0f && spinTimeLeft <= 0f) EnterWander();
    }

    void UpdateWander(bool sees, float dist)
    {
        if (ReactToPlayer(sees, dist)) return;
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
            EnterIdle();
    }

    void UpdateFlee(bool sees, float dist)
    {
        bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f;

        float safe = IsSkittish() ? detectionRadius * 1.1f : PersonalSpace() * 2f + 2f;
        if (arrived && dist < safe) PickFleePoint();

        if (stateTimer <= 0f && dist >= safe) EnterIdle();
    }

    void UpdateWatch(bool sees, float dist)
    {
        if (!sees) { EnterIdle(); return; }
        if (CheckStartle(dist)) return;

        if (IsFriendly()) { EnterApproach(); return; }

        if (dist > ComfortDist() + 1.5f) EnterApproach();
    }

    void UpdateApproach(bool sees, float dist)
    {
        if (!sees) { EnterIdle(); return; }
        if (CheckStartle(dist)) return;

        float stopDist = IsFriendly() ? orbitRadius + 0.3f : ComfortDist();
        agent.SetDestination(player.position);

        if (dist <= stopDist)
        {
            if (IsFriendly()) EnterPlay();
            else EnterWatch();
        }
    }

    void UpdatePlay(bool sees, float dist)
    {
        if (!sees && dist > detectionRadius) { EnterIdle(); return; }
        if (CheckStartle(dist)) return;

        orbitAngle += orbitSpeed * Time.deltaTime;
        float rad = orbitAngle * Mathf.Deg2Rad;
        Vector3 target = player.position + new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * orbitRadius;
        TrySetDestination(target);
        spinTimeLeft = Mathf.Max(spinTimeLeft, 0.2f);

        if (dist > ComfortDist() + 4f) EnterApproach();
    }

    bool ReactToPlayer(bool sees, float dist)
    {
        if (!sees || fleeCooldown > 0f) return false;

        if (IsSkittish())
        {
            EnterFlee();
            return true;
        }
        if (!trustLocked && dist < PersonalSpace()) { Startle(); return true; }

        PlayRandom(curiousSounds, true);
        if (IsFriendly()) EnterApproach(); else EnterWatch();
        return true;
    }

    bool CheckStartle(float dist)
    {
        if (trustLocked) return false;

        if (IsSkittish()) { EnterFlee(); return true; }

        bool tooClose = !IsFriendly() && dist < PersonalSpace();
        bool scaryMove = playerSpeed > scaryPlayerSpeed && dist < 4f;
        if (tooClose || scaryMove) { Startle(); return true; }
        return false;
    }

    void PickFleePoint()
    {
        Vector3 away = (transform.position - player.position);
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
        away.Normalize();

        float[] angles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 150f };
        foreach (float a in angles)
        {
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * away;
            if (TrySetDestination(transform.position + dir * fleeDistance)) return;
        }
    }

    bool TrySetDestination(Vector3 pos)
    {
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 4f, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            return agent.SetDestination(hit.position);
        }
        return false;
    }

    Vector3 RandomPointAround(Vector3 center, float radius)
    {
        Vector2 c = Random.insideUnitCircle * radius;
        return center + new Vector3(c.x, 0f, c.y);
    }

    void UpdateRotation(float dist)
    {
        if (spinTimeLeft > 0f)
        {
            spinTimeLeft -= Time.deltaTime;
            facingY += spinSpeed * Time.deltaTime;
        }
        else
        {
            Vector3 look = Vector3.zero;
            if (state == State.Watch || state == State.Approach || state == State.Play)
                look = player.position - transform.position;
            else if (agent.velocity.sqrMagnitude > 0.1f)
                look = agent.velocity;

            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
            {
                float target = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                facingY = Mathf.MoveTowardsAngle(facingY, target, turnSpeed * Time.deltaTime);
            }
        }
        visual.rotation = Quaternion.Euler(0f, facingY - startYaw + modelYawOffset, 0f) * baseRotation;
    }

    void UpdateSounds()
    {
        soundTimer -= Time.deltaTime;
        if (soundTimer > 0f) return;
        soundTimer = Random.Range(soundInterval.x, soundInterval.y);

        switch (state)
        {
            case State.Flee: PlayRandom(scaredSounds, false); break;
            case State.Watch:
            case State.Approach: PlayRandom(curiousSounds, false); break;
            case State.Play: PlayRandom(happySounds, false); break;
            default: PlayRandom(idleSounds, false); break;
        }
    }

    void PlayRandom(AudioClip[] clips, bool force)
    {
        if (clips == null || clips.Length == 0) return;

        if (!force && IsAnySoundPlaying()) return;

        int nextIndex = 1 - activeSoundIndex;
        AudioSource nextSource = soundSources[nextIndex];

        nextSource.Stop();
        nextSource.clip = null;
        nextSource.volume = 0f;
        fadingOut[nextIndex] = false;

        AudioSource currentSource = soundSources[activeSoundIndex];
        if (currentSource.isPlaying)
        {
            if (soundFadeOutTime <= 0f)
            {
                currentSource.Stop();
                currentSource.volume = 0f;
            }
            else
            {
                fadingOut[activeSoundIndex] = true;
                fadeOutTimer[activeSoundIndex] = 0f;
                fadeOutStartVolume[activeSoundIndex] = currentSource.volume;
            }
        }

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        nextSource.clip = clip;
        nextSource.pitch = Random.Range(pitchRange.x, pitchRange.y);
        nextSource.volume = 0f;
        nextSource.Play();

        activeSoundIndex = nextIndex;
    }

    bool IsAnySoundPlaying()
    {
        if (soundSources == null) return false;

        for (int i = 0; i < soundSources.Length; i++)
        {
            if (soundSources[i] != null && soundSources[i].isPlaying && !fadingOut[i])
                return true;
        }

        return false;
    }

    void UpdateSoundFades()
    {
        if (soundSources == null) return;

        for (int i = 0; i < soundSources.Length; i++)
        {
            AudioSource source = soundSources[i];
            if (source == null) continue;

            if (fadingOut[i])
            {
                fadeOutTimer[i] += Time.deltaTime;
                float t = soundFadeOutTime > 0f
                    ? Mathf.Clamp01(fadeOutTimer[i] / soundFadeOutTime)
                    : 1f;

                float smooth = Mathf.SmoothStep(0f, 1f, t);
                source.volume = fadeOutStartVolume[i] * (1f - smooth);

                if (t >= 1f)
                {
                    source.Stop();
                    source.clip = null;
                    source.volume = 0f;
                    fadingOut[i] = false;
                }

                continue;
            }

            if (!source.isPlaying || source.clip == null)
            {
                source.volume = 0f;
                continue;
            }

            float pitch = Mathf.Max(0.01f, Mathf.Abs(source.pitch));
            float elapsed = source.time / pitch;
            float remaining = (source.clip.length - source.time) / pitch;
            float clipDuration = source.clip.length / pitch;

            float effectiveFadeIn = Mathf.Min(soundFadeInTime, clipDuration * 0.5f);
            float effectiveFadeOut = Mathf.Min(soundFadeOutTime, clipDuration * 0.5f);

            float fadeIn = effectiveFadeIn > 0f
                ? Mathf.Clamp01(elapsed / effectiveFadeIn)
                : 1f;

            float fadeOut = effectiveFadeOut > 0f
                ? Mathf.Clamp01(remaining / effectiveFadeOut)
                : 1f;

            float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeIn, fadeOut));
            source.volume = soundVolume * fade;
        }
    }

    void OnDisable()
    {
        if (soundSources == null) return;

        for (int i = 0; i < soundSources.Length; i++)
        {
            if (soundSources[i] == null) continue;
            soundSources[i].Stop();
            soundSources[i].volume = 0f;
            fadingOut[i] = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow; Gizmos.DrawWireSphere(transform.position, detectionRadius);
        Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.position, Application.isPlaying ? PersonalSpace() : personalSpaceMax);
        Gizmos.color = Color.green; Gizmos.DrawWireSphere(Application.isPlaying ? home : transform.position, wanderRadius);
    }
}
