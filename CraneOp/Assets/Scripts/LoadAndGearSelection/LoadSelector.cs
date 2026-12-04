/*
    This script is responsible for handling the load and gear selection process.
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

public class LoadSelector : MonoBehaviour
{
    [SerializeField] CraneSequence craneSequence;
    [Header("UI References")]
    [SerializeField] List<Button> loadOptions;
    [SerializeField] TextMeshProUGUI selectedOptionText;
    [SerializeField] TextMeshProUGUI gearSelectionText;
    [SerializeField] List<GameObject> requiredGearObjects;
    [SerializeField] List<Image> requiredGearImages;
    [SerializeField] List<TextMeshProUGUI> requiredGearNames;
    [SerializeField] Sprite defaultButtonSprite;
    [SerializeField] Sprite selectedButtonSprite;

    [Header("Load")]
    [SerializeField] List<LoadDetails> allLoads;
    [System.Serializable]
    public class LoadDetails
    {
        public string loadName;
        public GameObject loadPrefab;
        public List<Sprite> gearSprites;
        public List<string> gearNames;
        public float hoistDownY;
        public float hoistUpY;
        public float startingRopeLength;
        public float loadSocketOffsetY;
        public float targetsYPos;
    }

    [Header("Load Tracking")]
    string currentSelectedOption = null;
    List<string> gearsToCheck;
  
    [Tooltip("Put all the gears here")]
    [SerializeField] List<XRGrabInteractable> allGears;
    [SerializeField] Transform loadSpawnPos;
    //XRGrabInteractable rejectedGear;
    [SerializeField] GameObject currentSpawnedLoad;
    public Material highlightMaterial;

    [Header("Things To Unlock")]
    [SerializeField] List<GameObject> disables;
    [SerializeField] List<GameObject> enables;
    public LineRenderer navigation;
    Coroutine waitingCoroutine;
    [SerializeField] LoadHookSettings loadHookSettings;

    [SerializeField] XRSocketInteractor shackleSocket;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Validation checks and initialisations
        if (craneSequence == null) craneSequence = FindAnyObjectByType<CraneSequence>();
        if (loadOptions == null || loadOptions.Count == 0) Debug.LogError("Please assign load options");
        if (selectedOptionText == null) Debug.LogWarning("Select Option Text is null. Please assign it in the inspector.");
        if (gearSelectionText == null) Debug.LogWarning("Gear Select Text is null. Please assign it in the inspector.");
        if (requiredGearImages == null || requiredGearImages.Count == 0) Debug.LogWarning("Gear images array is null. Please add images in the inspector");
        if (requiredGearNames == null || requiredGearNames.Count == 0) Debug.LogWarning("Gear names array is null. Please add names in the inspector.");
        if (requiredGearObjects == null || requiredGearObjects.Count == 0) Debug.LogWarning("Please assign the gameobjects of gear images and gear names.");
        else
        {
            foreach (GameObject obj in requiredGearObjects) obj.SetActive(false);
        }
        foreach (LoadDetails load in allLoads)
        {
            if (load.loadName == "") Debug.LogWarning("Give the load a name.");
            if (load.loadPrefab == null) Debug.LogWarning($"{load.loadName} prefab doesn't exist");
            if (load.gearSprites == null || load.gearSprites.Count == 0) Debug.LogWarning($"Assign gears for the {load.loadName}.");
            if (load.gearNames == null || load.gearNames.Count == 0) Debug.LogWarning("Name the gears.");
        }
        if (selectedOptionText != null) selectedOptionText.text = "Select a load.";
        if (gearsToCheck == null) gearsToCheck = new List<string>();
    }

    /// <summary>
    /// Select an option and toggle the interactable states of the other options.
    /// </summary>
    /// <param name="optionName"></param>
    public void ChooseOption(string optionName)
    {
        // validate: the name must match one of the buttons
        if (!loadOptions.Exists(b => b != null && b.name == optionName))
        {
            Debug.LogWarning($"LoadSelector: '{optionName}' is not a valid option.", this);
            return;
        }

        if (string.IsNullOrEmpty(currentSelectedOption))
        {
            // lock every other option
            currentSelectedOption = optionName;
            foreach (Button b in loadOptions)
            {
               b.interactable = (b.name == optionName);
               if (b.name == optionName)
                    b.GetComponent<Image>().sprite = selectedButtonSprite;
            }

            gearSelectionText.gameObject.SetActive(false);
            LoadReqGears(optionName);
        }
        else if (currentSelectedOption == optionName)
        {
            // unlock all options
            currentSelectedOption = null;
            foreach (Button b in loadOptions)
            {
                b.interactable = true;
                if (b.name == optionName)
                    b.GetComponent<Image>().sprite = defaultButtonSprite;
            }

            gearSelectionText.gameObject.SetActive(true);
            foreach(GameObject obj in requiredGearObjects) obj.SetActive(false);
            foreach(var gear in allGears)
            {
                GearSettings settings = gear.GetComponent<GearSettings>();
                if (settings == null) Debug.Log("Gear Settings now found", this);
                settings.HighlightUnhighlight(false);
            }                
            gearsToCheck.Clear();
        }

        LoadDetails details = GetLoad(currentSelectedOption);
        selectedOptionText.text = currentSelectedOption == null
            ? "Select a load."
            : $"Current Selection:\n{currentSelectedOption}";
    }

    /// <summary>
    /// Check if the load exists and gets its reference if it does.
    /// </summary>
    /// <param name="name"></param>
    /// <returns></returns>
    LoadDetails GetLoad(string name)
    {
        foreach (LoadDetails load in allLoads)
        {
            if (load.loadName == name) return load;
        }
        return null;
    }

    /// <summary>
    /// Load and show the relevant gears required for the load if the load exists and has data.
    /// </summary>
    /// <param name="optionName"></param>
    void LoadReqGears(string optionName)
    {
        // hide everything first
        foreach(GameObject obj in requiredGearObjects) obj.SetActive(false);
        LoadDetails details = GetLoad(optionName);
        if (details == null) return;

        int count = Mathf.Min(details.gearSprites.Count, details.gearNames.Count, requiredGearImages.Count, requiredGearNames.Count, requiredGearObjects.Count);

        // Updates the required gear lists and UIs
        for (int i = 0; i < count; i++)
        {
            requiredGearObjects[i].SetActive(true);
            requiredGearImages[i].sprite = details.gearSprites[i];
            requiredGearImages[i].preserveAspect = true;
            requiredGearNames[i].text = details.gearNames[i];
            gearsToCheck.Add(details.gearNames[i]);
        }

        foreach(var gear in allGears)
        {
            if (gearsToCheck.Contains(gear.name))
            {
                GearSettings settings = gear.GetComponent<GearSettings>();
                if (settings == null) Debug.Log("Gear Settings now found", this);
                settings.HighlightUnhighlight(true);
            }
            else
            {
                GearSettings settings = gear.GetComponent<GearSettings>();
                if (settings == null) Debug.Log("Gear Settings now found", this);
                settings.HighlightUnhighlight(false);
            }
        }
    }

    /// <summary>
    /// Coroutine that waits for a short duration after all required gears are placed, enable and disable items to allow the player to move on to the next station.
    /// </summary>
    IEnumerator WaitBeforeMoving()
    {
        // Spawn the load they have selected below the crane
        LoadDetails details = GetLoad(currentSelectedOption);
        if (details == null)
        {
            UI.Instance.UpdateFeedbackText("Select a load first.");
            yield break;
        }
        if (details.loadPrefab == null) yield break;

        // Adjust the hoistdown and hoistup pos to match the current load
        GameObject.Find("HoistDown").transform.localPosition = new Vector3(0, details.hoistDownY, 0);
        GameObject.Find("HoistUp").transform.localPosition = new Vector3(0, details.hoistUpY, 0);

        // Adjust the rope lengths to match the current load
        List<CraneRope> ropes = new List<CraneRope>(FindObjectsOfType<CraneRope>());
        foreach (CraneRope rope in ropes)
        {
            rope.ropeLength = details.startingRopeLength;
            rope.ApplyLength();
        }

        // Adjust the load socket position to match the current load
        GameObject loadSocket = GameObject.Find("LoadSocket");
        if (loadSocket != null)
        {
            Vector3 socketPos = loadSocket.transform.localPosition;
            socketPos.y = details.loadSocketOffsetY;
            loadSocket.transform.localPosition = socketPos;
        }
        else
        {
            Debug.LogWarning("LoadSocket not found in the scene.");
        }

        // Adjust the target positions to match the current load
        for (int i = 0; i < SignalmanManager.Instance.targets.Length-1; i++)
        {
            Vector3 targetPos = SignalmanManager.Instance.targets[i].transform.localPosition;
            targetPos.y = details.targetsYPos;
            SignalmanManager.Instance.targets[i].transform.localPosition = targetPos;
        }
        for (int i = 0; i < SignalmanManager.Instance.practiceTargets.Length-1; i++)
        {
            Vector3 targetPos = SignalmanManager.Instance.practiceTargets[i].transform.localPosition;
            targetPos.y = details.targetsYPos;
            SignalmanManager.Instance.practiceTargets[i].transform.localPosition = targetPos;
        }

        // Adjust the line renderer positions to match the current load
        if (craneSequence != null)
        {
            LineRenderer operationLineRenderer = craneSequence.operationLineRenderer.GetComponent<LineRenderer>();
            LineRenderer practiceLineRenderer = craneSequence.practiceLineRenderer.GetComponent<LineRenderer>();
            for (int i = 1; i < operationLineRenderer.positionCount; i++)
            {
                Vector3 targetPos = operationLineRenderer.GetPosition(i);
                targetPos.y = SignalmanManager.Instance.targets[i-1].transform.position.y;
                operationLineRenderer.SetPosition(i, targetPos);
            }
            for (int i = 1; i < practiceLineRenderer.positionCount; i++)
            {
                Vector3 targetPos = practiceLineRenderer.GetPosition(i);
                targetPos.y = SignalmanManager.Instance.practiceTargets[i-1].transform.position.y;
                practiceLineRenderer.SetPosition(i, targetPos);
            }
        }

        SpawnLoad();
        foreach(var grab in allGears)
        {
            var settings = grab.GetComponent<GearSettings>();
            settings.HighlightUnhighlight(false);
            if (settings == null || settings.gearType != GearType.Shackle) continue;
            if (!gearsToCheck.Contains(grab.name)) continue;
            AttachToSocket(grab);
            break;
        }
        GameObject.Find("ConfirmButton").GetComponent<Button>().interactable = false;
        foreach (Button b in loadOptions)
            b.interactable = false;
        yield return new WaitForSeconds(1f);

        if (disables != null && disables.Count != 0)
        {
            foreach (GameObject obj in disables)
            {
                obj.SetActive(false);
            }
        }
        if (enables != null && enables.Count != 0)
        {
            foreach (GameObject obj in enables)
            {
                obj.SetActive(true);
            }
        }
        HideUnusedGears();

        // Provide a navigation arrow to help players recognise where they need to go next
        if (navigation != null)
        {
            GameObject instructionCanvas = GameObject.Find("InstructionCanvas");
            if (instructionCanvas != null)
            {
                Vector3 targetPosition = instructionCanvas.transform.position;

                navigation.positionCount = 2;
                navigation.SetPosition(0, new Vector3(targetPosition.x-1, targetPosition.y+1, targetPosition.z));
                navigation.SetPosition(1, new Vector3(targetPosition.x-1, targetPosition.y, targetPosition.z));
            }
            else
            {
                Debug.LogWarning("InstructionCanvas not found in the scene.");
            }
        UI.Instance.UpdateFeedbackText("Section complete. Please proceed to crane operations.");
        }
    }

    /// <summary>
    /// Hides all gears that are not required for the selected load.
    /// </summary>
    void HideUnusedGears()
    {
        foreach (var gear in allGears)
            if (gear != null && !gearsToCheck.Contains(gear.name))
                gear.gameObject.SetActive(false);
    }

    /// <summary>
    /// Spawns the selected load at the designated spawn position.
    /// If a load is already spawned, it will be destroyed before spawning the new one.
    /// </summary>
    void SpawnLoad()
    {
        LoadDetails details = GetLoad(currentSelectedOption);
        if (details == null || details.loadPrefab == null)
        {
            Debug.LogError("Load or prefab missing");
            return;
        }
        if (loadSpawnPos == null)
        {
            Debug.LogWarning("loadSpawnPos not assigned.", this);
            return;
        }
        if (currentSpawnedLoad != null)
            Destroy(currentSpawnedLoad.gameObject);
        currentSpawnedLoad = Instantiate(details.loadPrefab, loadSpawnPos);
    }

    /// <summary>
    /// Confirms the selected load and starts the coroutine to wait before moving on to the next stage.
    /// This method ensures that the coroutine is not started multiple times if the player presses the confirm button repeatedly.
    /// </summary>
    public void ConfirmOption()
    {
        if (waitingCoroutine != null) return;
        waitingCoroutine = StartCoroutine(WaitBeforeMoving());
    }

    /// <summary>
    /// Attaches the selected gear to the shackle socket, ensuring that it is properly selected and locked in place.
    /// It also updates the interaction layers to prevent further manipulation of the gear.
    /// </summary>
    /// <param name="gear"></param>
    void AttachToSocket(XRGrabInteractable gear)
    {
        if (shackleSocket.hasSelection) return;
        shackleSocket.socketActive = true;
        if (gear.isSelected)                                   // a hand is holding it
            shackleSocket.interactionManager.SelectExit(gear.firstInteractorSelecting, gear);
        shackleSocket.interactionManager.SelectEnter(
            (IXRSelectInteractor)shackleSocket, (IXRSelectInteractable)gear);

        gear.interactionLayers &= ~InteractionLayerMask.GetMask("Gear");
        gear.interactionLayers |= InteractionLayerMask.GetMask("LockedGear");
        loadHookSettings.shackle = gear;
    }
}