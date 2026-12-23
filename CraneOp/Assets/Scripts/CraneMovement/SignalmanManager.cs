/*
    This script is responsible for managing the score and signalman signals in the game.
    It keeps track of the current signal, incorrect signals, and updates the UI accordingly.
*/
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using System.Text.RegularExpressions;

public class SignalmanManager : MonoBehaviour
{
    public float timeElapsed = 0f;
    public static SignalmanManager Instance;

    [Header("Signalman Settings")]
    [SerializeField] Transform trolley;
    [SerializeField] Transform bridgeCenter;
    string currentDirection;
    public string currentSignal = "";
    public string signalDecipher => currentSignal == "Completed" ? "Completed" : string.IsNullOrEmpty(currentDirection) ? "No signal found" : currentDirection;
    [SerializeField] TextMeshProUGUI signalText;
    Dictionary<string, Sprite> signalSprites = new Dictionary<string, Sprite>();
    public int incorrectSignals = 0;
    public int currentTargetIndex;
    public GameObject[] targets;
    public GameObject[] practiceTargets;
    public GameObject navUI;
    public GameObject practiceNavUI;
    GameObject currentNavUI => craneSequence.isPracticeMode ? practiceNavUI : navUI;
    string pendingSignal;
    string pendingDirection;
    float pendingSignalTimer;
    float signalStayTime = 0.2f; // Time in seconds to wait before updating the signalman signal
    
    [Header("Script References")]
    public CraneSequence craneSequence;

    [Header("Load Settings")]
    public bool isLoadAttached = false;
    [SerializeField] Transform loadPos; // Position of the load to determine its relation to the target area
    public GameObject[] currentTargets => craneSequence.isPracticeMode ? practiceTargets : targets;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
        }
        else
        {
            Instance = this;
        }
    }

    void Start()
    {
        Events.Instance.onLoadLoaded += OnLoadLoaded;
        Events.Instance.onLoadUnloaded += OnLoadUnloaded;
        
        craneSequence = FindAnyObjectByType<CraneSequence>();
        if (craneSequence == null)
        {
            Debug.LogError("CraneSequence script not found in the scene. Please ensure it is attached to a GameObject.");
        }

        // Initialize the signalman signal to the first target area
        currentTargetIndex = 0;

        // Ensure that there are target areas assigned in the inspector
        if (targets.Length == 0 || practiceTargets.Length == 0)
        {
            Debug.LogError("No target areas assigned to the SignalmanManager. Please assign target areas in the inspector.");
            return;
        }
        foreach (GameObject target in targets)
        {
            target.GetComponent<Collider>().enabled = false; // Disable the colliders for all target areas initially
            target.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (craneSequence.hasOperationCompleted || !craneSequence.startButtonPressed) return;
        if (craneSequence.isPracticeMode || craneSequence.isTogglingMode)
        {
            if (craneSequence.isPracticeMode)
                FindSignalDirection();
            else
                currentSignal = "Idle";
            return;
        }
        if (!craneSequence.hasOperationStarted) return;

        FindSignalDirection();
        if (craneSequence.hasOperationCompleted) return; // Stop updating the time and incorrect signals if the operation is complete
        timeElapsed += Time.deltaTime;
        UI.Instance.UpdateScoreText("TimeText", (int)timeElapsed, "Time Elapsed");
        UI.Instance.UpdateScoreText("IncorrectSignalsText", incorrectSignals, "Incorrect Travel Direction");
    }
    
    /// <summary>
    /// Once the crane enters the target area, move on to the next area
    /// </summary>
    public void NextArea()
    {
        if (!craneSequence.startButtonPressed || !craneSequence.firstButtonPressed) return;
        currentTargetIndex++;
        if (currentTargetIndex >= currentTargets.Length)
        {
            UI.Instance.UpdateFeedbackText(craneSequence.isPracticeMode ? "Practice mode completed!" : "All target areas completed!");
            if (!craneSequence.isPracticeMode)
            {
                Events.Instance.SequenceComplete();

                // Unsubscribe from events as the sequence is complete
                Events.Instance.onLoadLoaded -= OnLoadLoaded;
                Events.Instance.onLoadUnloaded -= OnLoadUnloaded;
            }

            currentSignal = "Completed";

            currentTargets[currentTargetIndex - 1].SetActive(false); // Hide the last target area

            return;
        }
        foreach (GameObject target in currentTargets)
            target.SetActive(false);

        currentTargets[currentTargetIndex].GetComponent<Collider>().enabled = true; // Enable the collider for the current target area
        currentTargets[currentTargetIndex].SetActive(true);
    }

    /// <summary>
    /// Updates the Signalman signal based on current position of the crane with respect to the target area.
    /// </summary>
    public void FindSignalDirection()
    {
        if (currentTargetIndex >= currentTargets.Length || loadPos == null) return;

        // Calculate the difference between the load's position and the current target area's position
        Vector3 diff = currentTargets[currentTargetIndex].transform.position - loadPos.position;
        string wantedDir = ComputeSignal(diff);
        string wanted = ToSignalName(wantedDir);

        if (wanted == currentSignal)
        {
            // Check if the wanted signal is the same as the current signal. If so, clear the pending signal.
            pendingSignal = null;
        }
        else if (wanted != pendingSignal)
        {
            // If the wanted signal is different from the current signal and also different from the pending signal, set it as the new pending signal and start the timer.
            pendingSignal = wanted;
            pendingDirection = wantedDir;
            pendingSignalTimer = Time.time; // Start the timer for the pending signal
        }
        else if (Time.time - pendingSignalTimer >= signalStayTime)
        {
            // If the pending signal has been held for the required time, update the current signal to the pending signal.
            currentSignal = wanted;
            currentDirection = pendingDirection;
            pendingSignal = null;
        }
    }

    /// <summary>
    /// Calculate which signal to show based by checking the distance between the load and the target centre.
    /// </summary>
    /// <param name="diff"></param>
    /// <returns></returns>
    string ComputeSignal(Vector3 diff)
    {
        // To prevent quick switching of signals due to load swinging, set a tolerance (min distance)
        const float tolerance = .5f;
        const float yTolerance = 0.05f;

        // If the crane is at the first or last target area, return "Up" or "Down" respectively
        if (currentTargetIndex == 0 || currentTargetIndex == targets.Length - 1)
        {
            if (Mathf.Abs(diff.y) < yTolerance)
                return "Stop";
            else
                return diff.y > 0 ? "Up" : "Down";
        }
        // Check if x and z are within the tolerance
        bool xAligned = Mathf.Abs(diff.x) <= tolerance;
        bool zAligned = Mathf.Abs(diff.z) <= tolerance;

        // Check if the load is aligned with either the x or z axis of the target area, and return the appropriate signal
        if (!xAligned || !zAligned)
        {
            // Determine which axis the load is more misaligned
            bool useX;
            if (xAligned) useX = false;
            else if (zAligned) useX = true;
            else
            {
                useX = true;
            }
            return useX ? (diff.x > 0 ? "East" : "West")
                        : (diff.z > 0 ? "North" : "South");
        }
        if (xAligned && zAligned && !(Mathf.Abs(diff.y) > yTolerance)) return "Stop";
        if (Mathf.Abs(diff.y) > yTolerance) return diff.y > 0 ? "Up" : "Down";
        return currentDirection; // If the load is aligned with the target area, return the current signal
    }

    /// <summary>
    /// Shows or hides the current target area based on whether the load is attached and the current signal index.
    /// </summary>
    /// <param name="show"></param>
    public void ShowTarget(bool show)
    {   
        practiceNavUI.SetActive(false);
        navUI.SetActive(false);
        currentNavUI.SetActive(true);
        // Hide all target areas initially
        foreach (GameObject target in currentTargets)
        {
            target.SetActive(false);
            target.GetComponent<Collider>().enabled = false;
        }

        // Show the current target area if the load is attached and the current signal index is valid
        if (currentTargetIndex < currentTargets.Length)
        {
            currentTargets[currentTargetIndex].GetComponent<Collider>().enabled = show;
            currentTargets[currentTargetIndex].SetActive(show);
        }
    }


    /// <summary>
    /// Determine the signal name based on the button that is supposed to be pressed.
    /// </summary>
    /// <param name="dir"></param>
    /// <returns></returns>
    string ToSignalName(string dir)
    {
        switch (dir)
        {
            case "Up":    return "HoistUp";
            case "Down":  return "HoistDown";
            case "North": return "TravelToMe";        // the signalman is on the north side
            case "South": return "TravelAwayFromMe";
            case "East":
            case "West":
                bool trolleyEastOfCentre = trolley.position.x > bridgeCenter.position.x;
                bool movingEast = dir == "East";
                bool towardCentre = movingEast != trolleyEastOfCentre;
                return towardCentre ? "TrolleyIn" : "TrolleyOut";
            default:      return dir;                 // "Stop" and anything else
        }
    }

    /// <summary>
    /// Check if the crane movement direction is correct.
    /// If it is not, increment the incorrect signals counter.
    /// </summary>
    /// <param name="direction"></param>
    public void CheckSignal(string direction)
    {
        if (!craneSequence.hasOperationStarted) return;
        if (direction != signalDecipher) incorrectSignals++;
    }

    /// <summary>
    /// Function to be used for event subscription.
    /// Toggles isLoadAttached, targets and the Crane Operation UIs (stats tracking)
    /// </summary>
    /// <param name="isLoading"></param>
    void loadLoaded(bool isLoading)
    {
        isLoadAttached = isLoading;
    }
    /// <summary>
    /// Update the signal text
    /// </summary>
    /// <param name="signal"></param>
    public void UpdateSignalmanText(string signal)
    {
        string pretty = Regex.Replace(currentSignal, "([a-z])([A-Z])", "$1 $2");
        signalText.text = pretty;
    }

    // Named methods for event subscription/unsubscription
    void OnLoadLoaded() => loadLoaded(true);
    void OnLoadUnloaded() => loadLoaded(false);
}