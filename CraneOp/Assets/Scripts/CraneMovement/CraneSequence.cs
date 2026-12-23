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

    [Header("Employee Details")]
    string employeeId;
    string employeeName;
    [SerializeField] TMP_InputField employeeIdInput;
    [SerializeField] TMP_InputField employeeNameInput;

    [Header("Practice Mode Settings")]
    [SerializeField] Button practiceModeButton;
    public bool isPracticeMode;
    public GameObject practiceLineRenderer;
    public GameObject operationLineRenderer;
    public bool isTogglingMode;

    [Header("Reset Settings")]
    public bool hasEastReached;
    public bool hasNorthReached;
    public bool isAtHome;

    [Header("Controller Buttons")]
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
    public bool firstButtonPressed = false; // Flag to indicate if a movement button has been pressed
    public bool startButtonPressed = false; // Flag to indicate if the start button has been pressed
    public bool hasOperationStarted = false; // Flag to indicate if the crane operation has started
    public bool hasOperationCompleted = false; // Flag to indicate if the crane operation has completed
    [SerializeField] List<GameObject> startLoadSelection;

    [Header("XR")]
    XRGrabInteractable loadInteractable; // Reference to the XRGrabInteractable component of the load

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
            Debug.LogWarning("No movement buttons assigned", this);
        }
        if (startButton == null) Debug.LogWarning("No start button assigned", this);
        if (stopButton == null) Debug.LogWarning("No stop button assigned", this);

        if (buttons != null && buttons.Count > 0)
            foreach (Button button in buttons)
                button.interactable = false; // Disable all buttons at the start of the sequence

        dangerZone.SetActive(false); // Disable the danger zone at the start of the sequence
        // Subscribe to the load loaded and sequence complete events to manage the load's interactable state
        Events.Instance.onLoadLoaded += () => {loadInteractable = loadHookSettings.load.GetComponent<XRGrabInteractable>(); SignalmanManager.Instance.currentTargetIndex = 0;};
        Events.Instance.onSequenceComplete += CompleteOperation;
    }

    void Update()
    {
        // If the load is not attached, return
        if (!SignalmanManager.Instance.isLoadAttached) return;

        // Ensure that if the player ends up pressing the e-stop button, still update the accuracy
        if (GameObject.Find("AccuracyText") != null)
            UI.Instance.UpdateScoreText("AccuracyText", (int)travelAccuracy, "Accuracy");
        
        // If start button not pressed or crane is reseting, return
        if (!startButtonPressed) return;
        if (isTogglingMode) return;

        // Display the correct linerenderer
        practiceLineRenderer.SetActive(isPracticeMode);
        operationLineRenderer.SetActive(!isPracticeMode);

        // Enable the movement buttons according to target index
        if (SignalmanManager.Instance.currentTargetIndex < SignalmanManager.Instance.currentTargets.Length)
        {
            if (SignalmanManager.Instance.currentTargetIndex == 0 || SignalmanManager.Instance.currentTargetIndex == SignalmanManager.Instance.currentTargets.Length - 1)
                ActivateHoistButtons(true); // Enable hoisting buttons if the crane is at the last target area
            else
                ActivateHoistButtons(false); // Disable hoisting buttons if the crane is not at the first or last target area
        }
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
        // If crane already moved once and the operation has not started, set the operation as started
        if (isCraneMoving && hasOperationStarted)
        {
            if (loadInteractable!=null)
            // Lock the load to not allow the player to interact with it throughout the operation
            loadInteractable.interactionLayers = InteractionLayerMask.GetMask("LockedLoad");
        }
        else
        {
            if (loadInteractable!=null)
            loadInteractable.interactionLayers = InteractionLayerMask.GetMask("Load");
        }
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
        UI.Instance.UpdateScoreText("WrongSignalStat", SignalmanManager.Instance.incorrectSignals, "Incorrect Travel Direction");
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
        // Prevent player from touching the buttons
        foreach (Button b in buttons)
        {
            if (b.GetComponent<ControllerState>().isButtonPressed)
            {
                UI.Instance.UpdateFeedbackText("Stop the crane from moving first.");
                return;
            }
        }

        // Set the bools and button states
        isTogglingMode = true;
        isPracticeMode = !isPracticeMode;
        if (!isPracticeMode) practiceModeButton.interactable = false;
        practiceModeButton.GetComponentInChildren<TextMeshProUGUI>().text = isPracticeMode ? "Practice Mode: ON" : "Practice Mode: OFF";
        practiceModeButton.GetComponent<Image>().sprite = isPracticeMode ? UI.Instance.greenShortButton : UI.Instance.redShortButton;
        ResetStats();
        EnableAllButtons(false);
        startButton.interactable = false;
        stopButton.interactable = false;

        // Disable all targets
        foreach (GameObject obj in SignalmanManager.Instance.practiceTargets)
            obj.SetActive(false);
        foreach (GameObject obj in SignalmanManager.Instance.targets)
            obj.SetActive(false);
        
        // Reset the crane
        if (isAtHome)
            FinishToggle();
        else
            StartCoroutine(ResetCraneAfterDelay(1.5f));
        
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
        // Reset all stats
        target = 0;
        totalError = 0f;
        travelAccuracy = 100f;
        hasOperationCompleted = false;
        SignalmanManager.Instance.currentTargetIndex = 0;
        SignalmanManager.Instance.incorrectSignals = 0;
        SignalmanManager.Instance.timeElapsed = 0f;
        travelAccuracy = 100f;

        // Update the UIs;
        UI.Instance.UpdateScoreText("IncorrectSignalsText", 0, "Incorrect Travel Direction");
        UI.Instance.UpdateScoreText("AccuracyText", 100, "Accuracy");
        UI.Instance.UpdateScoreText("TimeText", 0, "Time Elapsed");

        SignalmanManager.Instance.ShowTarget(true);
    }

    /// <summary>
    /// When the crane has reached/is at the reset trigger point, reset everything
    /// </summary>
    public void FinishToggle()
    {
        isTogglingMode = false;
        ResetStats();
        Events.Instance.StopMovement();
        startButton.interactable = true;
        stopButton.interactable = true;
        hasEastReached = false;
        hasNorthReached = false;
        firstButtonPressed = false;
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
        // Reset reached states
        hasEastReached = false;
        hasNorthReached = false;

        // Disable guiding lines
        practiceLineRenderer.SetActive(false);
        operationLineRenderer.SetActive(false);

        Events.Instance.StopMovement();
        UI.Instance.UpdateFeedbackText("Reseting crane state..");
        yield return new WaitForSeconds(delay); // Let the hook and ropes settle
        
        // 1. Reset East
        Events.Instance.MoveEast();
        UI.Instance.UpdateFeedbackText("Moving east..");
        while (!hasEastReached)
        {
            yield return null;
        }
        Events.Instance.StopMovement();
        yield return new WaitForSeconds(0.3f);   // let the hook and ropes settle

        // 2. Reset North
        Events.Instance.MoveNorth();
        UI.Instance.UpdateFeedbackText("Moving north..");
        while (!hasNorthReached)
        {
            yield return null;
        }
        Events.Instance.StopMovement();
        yield return new WaitForSeconds(0.3f);   // let the hook and ropes settle

        // 3. Reset Hoist
        UI.Instance.UpdateFeedbackText("Moving Down..");
        Events.Instance.HoistDown();
    }
}