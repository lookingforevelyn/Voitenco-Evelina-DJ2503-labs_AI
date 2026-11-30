using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DingusDialogueUI : MonoBehaviour
{
    [Header("UI Компоненты")]
    [Tooltip("Перетащи сюда панель с компонентом CanvasGroup")]
    public CanvasGroup dialogueCanvasGroup;
    [Tooltip("Иконка кота слева")]
    public Image portraitImage;
    [Tooltip("Текст диалога справа")]
    public TMP_Text dialogueText;

    [Header("Тайминги анимации (Инспектор)")]
    [Tooltip("Время плавного появления панели (сек)")]
    public float fadeInDuration = 0.4f;
    [Tooltip("Время плавного исчезновения панели (сек)")]
    public float fadeOutDuration = 0.4f;
    [Tooltip("Максимум секунд на экране до авто-исчезновения")]
    public float defaultDisplayDuration = 15.0f;
    [Tooltip("Кнопка пропуска текущего диалога")]
    public KeyCode skipKey = KeyCode.Return;

    [Header("Очередь (Инспектор)")]
    [Tooltip("Максимум диалогов в очереди одновременно")]
    public int maxQueueSize = 6;
    [Tooltip("Пауза тишины между репликами, если в очереди стоит следующая (сек)")]
    public float delayBetweenDialogues = 0.5f;
    [Tooltip("Событийная реплика старше этого времени в очереди считается неактуальной (сек)")]
    public float maxQueueAge = 20f;

    [Header("Время чтения (Инспектор)")]
    [Tooltip("Минимум секунд на чтение, если ждёт следующая реплика")]
    public float minReadTime = 2f;
    [Tooltip("Добавка секунд на каждый символ текста")]
    public float secondsPerChar = 0.04f;

    [Header("Аналитика чтения (Только просмотр)")]
    [SerializeField] private float averageSkipRatio = 7.5f;
    [SerializeField] private int totalDialoguesShown = 0;

    private float totalReadSeconds = 0f;
    private Queue<QueuedDialogue> queue = new Queue<QueuedDialogue>();
    private Dictionary<QueuedDialogue, float> enqueueTimes = new Dictionary<QueuedDialogue, float>();
    private QueuedDialogue currentDialogue;
    private Coroutine activeRoutine;
    private bool skipRequested = false;
    private float lastDialogueEndTime = -999f;

    public float SkipRatio => averageSkipRatio;
    public bool IsPlaying => currentDialogue != null;
    public int QueueCount => queue.Count;
    public float TimeSinceLastDialogueEnded => IsPlaying ? 0f : (Time.time - lastDialogueEndTime);
    public bool IsPlayingAmbientMonologue => currentDialogue != null && currentDialogue.isAmbientMonologue;
    public TypewriterText typewriter;

    private void Awake()
    {
        if (dialogueCanvasGroup != null)
        {
            dialogueCanvasGroup.alpha = 0f;
            dialogueCanvasGroup.blocksRaycasts = false;
            dialogueCanvasGroup.interactable = false;
        }
    }

    private void Update()
    {
        if (currentDialogue != null && (Input.GetKeyDown(skipKey) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            skipRequested = true;
        }
    }

    public bool EnqueueDialogue(QueuedDialogue item)
    {
        if (item.isAmbientMonologue && (IsPlaying || queue.Count > 0))
            return false;

        if (queue.Count >= maxQueueSize) return false;

        if (currentDialogue != null && currentDialogue.id == item.id) return false;
        foreach (var q in queue)
        {
            if (q.id == item.id) return false;
        }

        if (IsPlayingAmbientMonologue)
        {
            InterruptMonologueAndPlay(item);
            return true;
        }

        queue.Enqueue(item);
        enqueueTimes[item] = Time.time;

        if (activeRoutine == null)
        {
            activeRoutine = StartCoroutine(ProcessQueueRoutine());
        }
        return true;
    }

    public void InterruptMonologueAndPlay(QueuedDialogue urgentItem)
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        currentDialogue = null;

        Queue<QueuedDialogue> newQueue = new Queue<QueuedDialogue>();
        newQueue.Enqueue(urgentItem);
        enqueueTimes[urgentItem] = Time.time;
        while (queue.Count > 0)
        {
            newQueue.Enqueue(queue.Dequeue());
        }
        queue = newQueue;

        activeRoutine = StartCoroutine(ProcessQueueRoutine());
    }

    private float GetReadTime(QueuedDialogue d)
    {
        int len = d.text != null ? d.text.Length : 0;
        return Mathf.Clamp(minReadTime + len * secondsPerChar, minReadTime, defaultDisplayDuration);
    }

    private IEnumerator ProcessQueueRoutine()
    {
        while (queue.Count > 0)
        {
            var next = queue.Dequeue();

            if (!next.isPriority && enqueueTimes.TryGetValue(next, out float queuedAt)
                && Time.time - queuedAt > maxQueueAge)
            {
                enqueueTimes.Remove(next);
                continue;
            }
            enqueueTimes.Remove(next);

            currentDialogue = next;
            skipRequested = false;

            if (portraitImage != null && currentDialogue.portrait != null)
                portraitImage.sprite = currentDialogue.portrait;

            if (typewriter != null)
                {
                typewriter.Show(currentDialogue.text);
                }
            else if (dialogueText != null)
                {
                dialogueText.text = currentDialogue.text;
                }

            yield return StartCoroutine(FadeCanvas(dialogueCanvasGroup != null ? dialogueCanvasGroup.alpha : 0f, 1f, fadeInDuration));

            float maxTime = currentDialogue.duration > 0f ? currentDialogue.duration : defaultDisplayDuration;
            float readTime = Mathf.Min(GetReadTime(currentDialogue), maxTime);
            float elapsed = 0f;

            while (elapsed < maxTime && !skipRequested)
            {
            elapsed += Time.deltaTime;

            if (typewriter != null && typewriter.IsTyping)
            {
            yield return null;
            continue;
            }

            if (queue.Count > 0 && elapsed >= readTime)
            break;

            yield return null;
            }

if (skipRequested && typewriter != null && typewriter.IsTyping)
{
    typewriter.Skip();
}

            RecordReadTime(Mathf.Clamp(elapsed, 0f, maxTime));

            yield return StartCoroutine(FadeCanvas(1f, 0f, fadeOutDuration));

            var callback = currentDialogue.onComplete;
            currentDialogue = null;
            lastDialogueEndTime = Time.time;
            callback?.Invoke();

            if (queue.Count > 0 && delayBetweenDialogues > 0f)
            {
                yield return new WaitForSeconds(delayBetweenDialogues);
            }
        }

        activeRoutine = null;
    }

    private void RecordReadTime(float seconds)
    {
        totalReadSeconds += seconds;
        totalDialoguesShown++;
        averageSkipRatio = totalReadSeconds / totalDialoguesShown;
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
    {
        if (dialogueCanvasGroup == null) yield break;

        if (duration <= 0.01f)
        {
            dialogueCanvasGroup.alpha = to;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            dialogueCanvasGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        dialogueCanvasGroup.alpha = to;
    }
}
