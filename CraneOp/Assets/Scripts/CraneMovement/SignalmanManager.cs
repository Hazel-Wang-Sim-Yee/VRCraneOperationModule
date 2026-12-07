/*
    This script is responsible for managing the score and signalman signals in the game.
    It keeps track of the current signal, incorrect signals, and updates the UI accordingly.
*/
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class SignalmanManager : MonoBehaviour
{
    public float timeElapsed = 0f;
    public static SignalmanManager Instance;

    [Header("Signalman Settings")]
    [SerializeField] GameObject craneOpsUis;
    public TextMeshProUGUI signalmanSignal;
    public string currentSignal = "";
    public string signalDecipher => currentSignal switch
    {
        // How to add: Example HoistUpSlowly can be "HoistUpSlowly" => "Up"
        "HoistUp"          => "Up",
        "HoistDown"        => "Down",
        "TrolleyIn"        => "East",
        "TrolleyOut"       => "West",
        "TravelToMe"       => "North",
        "TravelAwayFromMe" => "South",
        "Completed"        => "Completed",
        "Stop"             => "Stop",
        _                  => "No signal found" // Default
    };
    [SerializeField] Image signalImage;
    [System.Serializable]
    public class SignalSprite
    {
        public string signal;   // must match currentSignal exactly: "Up", "East", ...
        public Sprite sprite;
    }

    [SerializeField] List<SignalSprite> signalSpriteList;
    Dictionary<string, Sprite> signalSprites = new Dictionary<string, Sprite>();
    public int incorrectSignals = 0;
    public int currentTargetIndex;
    public GameObject[] targets;
    public GameObject[] practiceTargets;
    public GameObject navUI;
    public GameObject practiceNavUI;
    GameObject currentNavUI => craneSequence.isPracticeMode ? practiceNavUI : navUI;
    string pendingSignal;
    float pendingSignalTimer;
    float signalStayTime = 0.2f; // Time in seconds to wait before updating the signalman signal
    
    [Header("Script References")]
    CraneSequence craneSequence;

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
        if (targets.Length == 0)
        {
            Debug.LogError("No target areas assigned to the SignalmanManager. Please assign target areas in the inspector.");
            return;
        }
        foreach (GameObject target in targets)
        {
            target.GetComponent<Collider>().enabled = false; // Disable the colliders for all target areas initially
            target.SetActive(false);
        }

        // Initialize the incorrect signals count in the UI
        UI.Instance.UpdateScoreText("IncorrectSignalsText", incorrectSignals, "Incorrect Signals");
        craneOpsUis.SetActive(false);
        foreach (var s in signalSpriteList)
            signalSprites[s.signal] = s.sprite;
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
        if (craneOpsUis.activeSelf == false)
            craneOpsUis.SetActive(true);
        FindSignalDirection();
        if (craneSequence.hasOperationCompleted) return; // Stop updating the time and incorrect signals if the operation is complete
        timeElapsed += Time.deltaTime;
        UI.Instance.UpdateScoreText("TimeText", (int)timeElapsed, "Time Elapsed");
        UI.Instance.UpdateScoreText("IncorrectSignalsText", incorrectSignals, "Incorrect Signals");
    }
    
    /// <summary>
    /// Once the crane enters the target area, move on to the next area
    /// </summary>
    public void NextArea()
    {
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
                    
                signalmanSignal.text = "Completed";
                currentSignal = "Completed";
                signalImage.sprite = signalSprites[currentSignal];
            }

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
        string wanted = ComputeSignal(diff);

        if (wanted == currentSignal)
        {
            // Check if the wanted signal is the same as the current signal. If so, clear the pending signal.
            pendingSignal = null;
        }
        else if (wanted != pendingSignal)
        {
            // If the wanted signal is different from the current signal and also different from the pending signal, set it as the new pending signal and start the timer.
            pendingSignal = wanted;
            pendingSignalTimer = Time.time; // Start the timer for the pending signal
        }
        else if (Time.time - pendingSignalTimer >= signalStayTime)
        {
            // If the pending signal has been held for the required time, update the current signal to the pending signal.
            currentSignal = wanted;
            pendingSignal = null;
        }

        signalmanSignal.text = currentSignal;
        if (signalSprites.TryGetValue(signalDecipher, out var sp))
            signalImage.sprite = sp;
        signalImage.preserveAspect = true;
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

        // If the crane is at the first or last target area, return "Up" or "Down" respectively
        if (currentTargetIndex == 0 || currentTargetIndex == targets.Length - 1) return diff.y > 0 ? "HoistUp" : "HoistDown";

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
            return useX ? (diff.x > 0 ? "TrolleyIn" : "TrolleyOut")
                        : (diff.z > 0 ? "TravelToMe" : "TravelAwayFromMe");
        }
        if (xAligned && zAligned && !(Mathf.Abs(diff.y) > tolerance)) return "Stop";
        if (Mathf.Abs(diff.y) > tolerance) return diff.y > 0 ? "HoistUp" : "HoistDown";
        return currentSignal; // If the load is aligned with the target area, return the current signal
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
    /// Check if the crane movement direction is correct.
    /// If it is not, increment the incorrect signals counter.
    /// </summary>
    /// <param name="direction"></param>
    public void CheckSignal(string direction)
    {
        if (!craneSequence.hasOperationStarted) return;
        if (direction != signalDecipher) incorrectSignals++;
    }

    void loadLoaded(bool isLoading)
    {
        isLoadAttached = isLoading;
        ShowTarget(isLoading);
        if (craneOpsUis == null) Debug.LogError("Unable to find crane ops UIs.", this);
        else craneOpsUis.SetActive(isLoading);
    }

    // Named methods for event subscription/unsubscription
    void OnLoadLoaded() => loadLoaded(true);
    void OnLoadUnloaded() => loadLoaded(false);
}