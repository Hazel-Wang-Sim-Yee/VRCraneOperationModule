/*
    This script is responsible for managing the crane sequence in the game.
    It keeps track of the current signal from the signalman, manages the state of the crane's movement, and enables or disables the appropriate buttons based on the crane's state.
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.Rendering;

public class CraneSequence : MonoBehaviour
{
    [SerializeField] GameObject dangerZone;
    string employeeId;
    string employeeName;
    [SerializeField] TMP_InputField employeeIdInput;
    [SerializeField] TMP_InputField employeeNameInput;

    [Header("Practice Mode Settings")]
    [SerializeField] Button practiceModeButton;
    public bool isPracticeMode;
    [SerializeField] GameObject practiceLineRenderer;
    [SerializeField] GameObject operationLineRenderer;
    public bool isTogglingMode;

    [Header("Controller Buttons (automatically assigned if not set)")]
    public List<Button> buttons = new List<Button>(); // Array of buttons to be activated/deactivated
    public Button startButton;
    public Button stopButton;

    [Header("Target Tracking")]
    public bool isCraneMoving = false; // Flag to indicate if the crane is moving
    float totalError;
    int target;
    public float travelAccuracy;
    [SerializeField] float maxDistance = 1f;

    [Header("Operation State")]
    public bool startButtonPressed = false; // Flag to indicate if the start button has been pressed
    public bool isHookReady = false;
    public bool hasOperationStarted = false; // Flag to indicate if the crane operation has started
    public bool hasOperationCompleted = false; // Flag to indicate if the crane operation has completed
    XRGrabInteractable loadInteractable; // Reference to the XRGrabInteractable component of the load
    public XRSocketInteractor shackleSocket;
    [SerializeField] List<GameObject> startLoadSelection;

    [Header("Script References")]
    [SerializeField] LoadHookSettings loadHookSettings; // Reference to the LoadHookSettings script to manage the load's state
    
    void Start()
    {
        if (loadHookSettings == null)
        {
            loadHookSettings = FindAnyObjectByType<LoadHookSettings>();
            if (loadHookSettings == null)
                Debug.LogError("LoadHookSettings script not found in the scene. Please ensure it is attached to a GameObject.");
        }
        
        // Auto-find might be broken at times so assign the buttons manually in the inspector to prevent issues.
        if (buttons == null || buttons.Count == 0)
        {
            buttons.Add(GameObject.Find("East").GetComponent<Button>());
            buttons.Add(GameObject.Find("West").GetComponent<Button>());
            buttons.Add(GameObject.Find("North").GetComponent<Button>());
            buttons.Add(GameObject.Find("South").GetComponent<Button>());
            buttons.Add(GameObject.Find("Up").GetComponent<Button>());
            buttons.Add(GameObject.Find("Down").GetComponent<Button>());
        }
        if (startButton == null) startButton = GameObject.Find("Start").GetComponent<Button>();
        if (stopButton == null) stopButton = GameObject.Find("Stop").GetComponent<Button>();

        foreach (Button button in buttons)
            button.interactable = false; // Disable all buttons at the start of the sequence

        dangerZone.SetActive(false); // Disable the danger zone at the start of the sequence
        // Subscribe to the load loaded and sequence complete events to manage the load's interactable state
        Events.Instance.onLoadLoaded += () => {loadInteractable = loadHookSettings.load.GetComponent<XRGrabInteractable>(); SignalmanManager.Instance.currentSignalIndex = 0;};
        Events.Instance.onSequenceComplete += CompleteOperation;
    }

    void Update()
    {
        // If the load is not attached or the start button has not been pressed, return early to prevent further processing
        if (!SignalmanManager.Instance.isLoadAttached) return;
        practiceLineRenderer.SetActive(isPracticeMode);
        operationLineRenderer.SetActive(!isPracticeMode);
        if (!startButtonPressed) return;
        if (isTogglingMode) return;
        if (isPracticeMode)
        {
            if (SignalmanManager.Instance.currentSignalIndex < SignalmanManager.Instance.practiceTargets.Length)
                if (SignalmanManager.Instance.currentSignalIndex == 0 || SignalmanManager.Instance.currentSignalIndex == SignalmanManager.Instance.practiceTargets.Length - 1)
                    ActivateHoistButtons(true); // Enable hoisting buttons if the crane is at the last target area
                else
                    ActivateHoistButtons(false); // Disable hoisting buttons if the crane is not at the first or last target area
        }
        else
        {
            if (SignalmanManager.Instance.currentSignalIndex < SignalmanManager.Instance.targets.Length)
                if (SignalmanManager.Instance.currentSignalIndex == 0 || SignalmanManager.Instance.currentSignalIndex == SignalmanManager.Instance.targets.Length - 1)
                    ActivateHoistButtons(true); // Enable hoisting buttons if the crane is at the last target area
                else
                    ActivateHoistButtons(false); // Disable hoisting buttons if the crane is not at the first or last target area
            if (SignalmanManager.Instance.currentSignalIndex >= 1)
            {
                practiceModeButton.interactable = false; // Disable the practice mode button if the crane has moved at least once
            }
        }

        if (isPracticeMode) return;
        UI.Instance.UpdateScoreText("AccuracyText", (int)travelAccuracy, "Accuracy");
    }

    /// <summary>
    /// Activates or deactivates the buttons based on the crane's state.
    /// If the crane is hoisting, it disables movement buttons and enables hoist buttons.
    /// If the crane is not hoisting, it enables movement buttons and disables hoist buttons.
    /// </summary>
    /// <param name="isHoisting"></param>
    public void ActivateHoistButtons(bool isHoisting)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (buttons[i].name == "Up" || buttons[i].name == "Down")
                buttons[i].interactable = isHoisting;
            else
                buttons[i].interactable = !isHoisting;
        }
    }

    /// <summary>
    /// Sets the state of the crane's movement.
    /// </summary>
    public void SetCraneMovingState(bool moving)
    {
        isCraneMoving = moving;
        if (!isHookReady) return;
        // If crane already moved once and the operation has not started, set the operation as started
        if (isCraneMoving && hasOperationStarted)
            if (loadInteractable!=null)
            // Lock the load to not allow the player to interact with it throughout the operation
            loadInteractable.interactionLayers = InteractionLayerMask.GetMask("LockedLoad");
        else
            if (loadInteractable!=null)
            loadInteractable.interactionLayers = InteractionLayerMask.GetMask("Load");
    }

    /// <summary>
    /// Completes the crane operation by unlocking the load for interaction and displaying the final score canvas with relevant statistics.
    /// </summary>
    void CompleteOperation()
    {
        SFXHandler.Instance.Play(SFXHandler.Instance.completed);
        hasOperationCompleted = true;
        if (loadInteractable != null)
            loadInteractable.interactionLayers = InteractionLayerMask.GetMask("Load");
        UI.Instance.finalScoreCanvas.gameObject.SetActive(true);

        if (isPracticeMode) return;
        UI.Instance.UpdateScoreText("CollisionStat", FindAnyObjectByType<CollisionManager>().totalCollisions, "Total Collisions");
        UI.Instance.UpdateScoreText("WrongSignalStat", SignalmanManager.Instance.incorrectSignals, "Wrong Signals");
        UI.Instance.UpdateScoreText("AccuracyStat", (int)travelAccuracy, "Accuracy");

        CSVWriter.Instance.AddEntry(employeeId, employeeName, SignalmanManager.Instance.timeElapsed, FindAnyObjectByType<CollisionManager>().totalCollisions, SignalmanManager.Instance.incorrectSignals, travelAccuracy);
    }


    /// <summary>
    /// Starts the crane operation when the start button is pressed.
    /// If the start button is pressed, it enables the hoisting buttons if the hook is not ready.
    /// </summary>
    public void StartOperation(bool start)
    {
        startButtonPressed = start;
        if (startButtonPressed)
        {
            hasOperationStarted = true; // Set the operation state to started when the start button is pressed
            dangerZone.SetActive(true);
            if (!isHookReady)
                ActivateHoistButtons(true); // Enable hoisting buttons if the hook is not ready
        } else
        {
            EnableAllButtons(false); // Disable all buttons if the start button is not pressed
            hasOperationStarted = false; // Reset the operation state if the start button is not pressed
            Events.Instance.StopMovement();
            isCraneMoving = false;
            dangerZone.SetActive(false);
        }

        UI.Instance.UpdateFeedbackText(startButtonPressed ? "Operation Started!" : "Operation Stopped!");
    }
    
    /// <summary>
    /// Enables or disables all buttons in the crane sequence.
    /// </summary>
    /// <param name="enable"></param>
    public void EnableAllButtons(bool enable)
    {
        foreach (Button button in buttons)
            button.interactable = enable;
    }

    /// <summary>
    /// Calculates the distance between the load and the target to determine accuracy
    /// </summary>
    /// <param name="error"></param>
    public void CalculatePlacement(float error)
    {
        target++;
        if (target == 1) { totalError = 0; travelAccuracy = 100; return; }

        totalError += error;
        float average = totalError / (target - 1);
        travelAccuracy = Mathf.Clamp01(1f - average / maxDistance) * 100f;
    }


    /// <summary>
    /// Toggles the practice mode on or off, resets the crane operation state, and enables/disables the appropriate target areas based on the mode.
    /// </summary>
    public void TogglePracticeMode()
    {
        isTogglingMode = true;
        isPracticeMode = !isPracticeMode;
        practiceModeButton.GetComponentInChildren<TextMeshProUGUI>().text = isPracticeMode ? "Practice Mode: ON" : "Practice Mode: OFF";
        practiceModeButton.GetComponent<Image>().sprite = isPracticeMode ? UI.Instance.greenShortButton : UI.Instance.redShortButton;
        ResetStats();
        EnableAllButtons(false);
        startButton.interactable = false;
        stopButton.interactable = false;

        // Reset the crane
        StartCoroutine(ResetCraneAfterDelay(1.5f));
        
        foreach (GameObject obj in SignalmanManager.Instance.practiceTargets)
            obj.SetActive(isPracticeMode);
        foreach (GameObject obj in SignalmanManager.Instance.targets)
            obj.SetActive(!isPracticeMode);
    }

    /// <summary>
    /// Sets the input fields for employee ID and name to the provided values.
    /// </summary>
    public void SetNewEmployee()
    {
        employeeId = employeeIdInput.text.Trim();
        employeeName = employeeNameInput.text.Trim();
        if (string.IsNullOrEmpty(employeeId) || string.IsNullOrWhiteSpace(employeeId) || string.IsNullOrEmpty(employeeName) || string.IsNullOrWhiteSpace(employeeName))
        {
            UI.Instance.UpdateFeedbackText("Please fill in all the fields.");
            return;
        }
        foreach(GameObject obj in startLoadSelection)
            obj.SetActive(true);
        GameObject.Find("EmployeeEntryCanvas").SetActive(false);
    }

    /// <summary>
    /// Resets the crane operation statistics, including target count, total error, travel accuracy, and operation state.
    /// It also resets the signalman manager's current signal index, incorrect signals count, and time elapsed, and updates the UI to reflect the reset state.
    /// </summary>
    public void ResetStats()
    {
        target = 0;
        totalError = 0f;
        travelAccuracy = 100f;
        hasOperationCompleted = false;
        SignalmanManager.Instance.currentSignalIndex = 0;
        SignalmanManager.Instance.incorrectSignals = 0;
        SignalmanManager.Instance.timeElapsed = 0f;
        travelAccuracy = 100f;
        UI.Instance.UpdateScoreText("IncorrectSignalsText", 0, "Incorrect Signals");
        UI.Instance.UpdateScoreText("AccuracyText", 100, "Accuracy");
        UI.Instance.UpdateScoreText("TimeText", 0, "Time Elapsed");
        SignalmanManager.Instance.ShowTarget(true);
    }

    /// <summary>
    /// Coroutine to reset the crane's position after a specified delay.
    /// It stops the crane's movement, waits for the delay, and then moves the crane back to its default position (East, North, Hoist Down).
    /// This is used when toggling between practice and operation mode to ensure the crane is in the correct starting position for the new mode.
    /// </summary>
    /// <param name="delay"></param>
    /// <returns></returns>
    IEnumerator ResetCraneAfterDelay(float delay)
    {
        Events.Instance.StopMovement();
        yield return new WaitForSeconds(delay);
        Events.Instance.MoveEast();
        Events.Instance.MoveNorth();
        Events.Instance.HoistDown();
    }
}