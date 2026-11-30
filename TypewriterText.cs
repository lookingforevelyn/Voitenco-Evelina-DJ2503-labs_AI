using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class TypewriterText : MonoBehaviour
{
    [Header("Текст")]
    public TMP_Text textComponent;

    [Header("Скорость печати")]
    [Tooltip("Секунд между буквами (0.04 = быстро, 0.08 = медленно)")]
    public float delayPerChar = 0.04f;
    [Tooltip("Доп. пауза после . , ! ? : ;")]
    public float punctuationPause = 0.15f;

    [Header("Звук (как в Undertale)")]
    public AudioSource audioSource;
    [Tooltip("Один или несколько коротких блипов. Если несколько, выбирается случайный")]
    public AudioClip[] blipClips;
    [Tooltip("Играть звук каждые N букв (1 = на каждую, 2 = через одну)")]
    public int blipEveryNChars = 2;
    public float minPitch = 0.95f;
    public float maxPitch = 1.05f;

    [Header("Пропуск")]
    public KeyCode skipKey = KeyCode.Space;

    [Header("События")]
    public UnityEvent onTypingStarted;
    public UnityEvent onTypingFinished;

    private void OnEnable()
{
    if (GameManager.Instance != null)
    {
        GameManager.Instance.SettingsChanged += ApplyDialogueVolume;
        ApplyDialogueVolume();
    }
}

private void OnDisable()
{
    if (GameManager.Instance != null)
    {
        GameManager.Instance.SettingsChanged -= ApplyDialogueVolume;
    }
}

private void ApplyDialogueVolume()
{
    if (audioSource != null && GameManager.Instance != null)
    {
        audioSource.volume = GameManager.Instance.DialogueVolume;
    }
}

    private Coroutine typingRoutine;
    private bool isTyping = false;

    public bool IsTyping => isTyping;

    void Update()
    {
        if (isTyping && Input.GetKeyDown(skipKey))
            Skip();
    }

    public void Show(string message)
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        typingRoutine = StartCoroutine(TypeRoutine(message));
    }

    public void Skip()
    {
        if (!isTyping) return;

        if (typingRoutine != null)
            StopCoroutine(typingRoutine);

        textComponent.maxVisibleCharacters = int.MaxValue;
        FinishTyping();
    }

    IEnumerator TypeRoutine(string message)
    {
        isTyping = true;
        onTypingStarted?.Invoke();

        textComponent.text = message;
        textComponent.maxVisibleCharacters = 0;
        textComponent.ForceMeshUpdate();

        TMP_TextInfo info = textComponent.textInfo;
        int total = info.characterCount;
        int soundCounter = 0;

        for (int i = 0; i < total; i++)
        {
            textComponent.maxVisibleCharacters = i + 1;

            char c = info.characterInfo[i].character;
            bool isSilent = char.IsWhiteSpace(c) || char.IsPunctuation(c);

            if (!isSilent)
            {
                soundCounter++;
                if (soundCounter >= blipEveryNChars)
                {
                    soundCounter = 0;
                    PlayBlip();
                }
            }

            float wait = delayPerChar;
            if (c == '.' || c == ',' || c == '!' || c == '?' || c == ':' || c == ';')
                wait += punctuationPause;

            yield return new WaitForSecondsRealtime(wait);
        }

        FinishTyping();
    }

    void FinishTyping()
    {
        isTyping = false;
        typingRoutine = null;
        onTypingFinished?.Invoke();
    }

    void PlayBlip()
    {
        if (audioSource == null || blipClips == null || blipClips.Length == 0)
            return;

        AudioClip clip = blipClips[Random.Range(0, blipClips.Length)];
        if (clip == null) return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip);
    }
}
