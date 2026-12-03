using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    public static event Action OnDialogueStarted;
    public static event Action OnDialogueEnded;

    [Header("Referencias UI")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueBodyText;
    public GameObject talkPrompt;

    [Header("Configuración")]
    public float typingSpeed = 0.03f;

    private Queue<DialogueLine> linesQueue = new Queue<DialogueLine>();
    private bool isDialogueActive = false;
    public bool IsDialogueActive => isDialogueActive;
    private bool isTyping = false;
    private string currentFullText = "";
    private Coroutine typingCoroutine;
    private Action onCompleteCallback;


    void Awake()
    {
        if (dialoguePanel == null)
        {
            Debug.LogWarning("DialogueManager requires a dialogue panel.", this);
            enabled = false;
            return;
        }

        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        dialoguePanel.SetActive(false);
    }

    void Update()
    {
        if (talkPrompt == null) return;

        DialogueTrigger trigger = DialogueTrigger.TriggerActualCercano;
        bool decisionOpen = DecisionsUIManager.Instance != null &&
                            DecisionsUIManager.Instance.panelDecisiones != null &&
                            DecisionsUIManager.Instance.panelDecisiones.activeInHierarchy;
        bool showPrompt = !isDialogueActive && !decisionOpen && trigger != null && trigger.CanTalk();
        if (talkPrompt.activeSelf != showPrompt) talkPrompt.SetActive(showPrompt);
    }

    // CONECTA ESTE MÉTODO AL EVENTO "Talk" EN EL COMPONENTE PlayerInput DEL JUGADOR
    public void OnTalkInput(InputAction.CallbackContext context)
    {
        // Solo reaccionamos en el instante exacto en que se pulsa el clic (performed), no al soltarlo
        if (!context.performed || !isDialogueActive) return;

        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            dialogueBodyText.text = currentFullText;
            isTyping = false;
        }
        else
        {
            DisplayNextLine();
        }
    }

    public void StartDialogue(DialogueData conversation, Action onFinished = null)
    {
        if (conversation == null || conversation.lines.Count == 0) return;

        onCompleteCallback = onFinished;
        isDialogueActive = true;
        dialoguePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerController.Instance.moveAction.Disable();
        PlayerController.Instance.lookAction.Disable();
        PlayerController.Instance.CreateCheckpointAction.Disable();
        PlayerController.Instance.RespawnAction.Disable();

        linesQueue.Clear();
        foreach (DialogueLine line in conversation.lines)
        {
            linesQueue.Enqueue(line);
        }

        OnDialogueStarted?.Invoke();
        DisplayNextLine();
    }

    public void DisplayNextLine()
    {
        if (linesQueue.Count == 0)
        {
            EndDialogue();
            return;
        }

        DialogueLine currentLine = linesQueue.Dequeue();

        if (speakerNameText != null)
            speakerNameText.text = currentLine.speakerName;

        currentFullText = currentLine.text;

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeSentence(currentFullText));
    }

    private IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        dialogueBodyText.text = "";

        foreach (char letter in sentence.ToCharArray())
        {
            dialogueBodyText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;
    }

    private void EndDialogue()
    {
        isDialogueActive = false;
        dialoguePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        PlayerController.Instance.lookAction.Enable();
        PlayerController.Instance.moveAction.Enable();
        PlayerController.Instance.CreateCheckpointAction.Enable();
        PlayerController.Instance.RespawnAction.Enable();

        OnDialogueEnded?.Invoke();

        onCompleteCallback?.Invoke();
        onCompleteCallback = null;
    }
}