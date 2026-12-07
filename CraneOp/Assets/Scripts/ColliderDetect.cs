/*
    This script is responsible for detecting collisions and triggers in the game.
*/
using UnityEngine;
using System.Collections;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit;

public class ColliderDetect : MonoBehaviour
{
    [Header("Collision Settings")]
    public int collisions = 0;
    bool ableToCollide = true;
    Coroutine collisionCoroutine; // Store the coroutine to prevent multiple coroutines from running simultaneously
    float collisionCooldown = 2f;

    [Header("Script References")]
    [SerializeField] private CraneSequence craneSequence;
    [SerializeField] LoadSelector loadSelector;
    [SerializeField] Pivot pivot;

    [Header("Colour Settings")]
    [SerializeField] private Material insideColor;
    [SerializeField] private Material outsideColor;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }
    
    void Start()
    {
        StopAllCoroutines(); // Ensure no coroutines are running at the start
        if (craneSequence == null)
        {
            craneSequence = FindAnyObjectByType<CraneSequence>();
            if (craneSequence == null)
                Debug.LogError("CraneSequence script not found in the scene. Please ensure it is attached to a GameObject.");
        }
        if (insideColor == null)
            Debug.LogWarning("Inside color not assigned. Please assign a material in the inspector if needed.");
        if (outsideColor == null)
            Debug.LogWarning("Outside color not assigned. Please assign a material in the inspector if needed.");
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.name == "Load")
            if (ableToCollide)
                collisionCoroutine = StartCoroutine(ResetCollision());
    }

    void OnDisable()
    {
        if (collisionCoroutine != null)
        {
            StopCoroutine(collisionCoroutine);
            collisionCoroutine = null;
        }

        ableToCollide = false;
    }

    void OnEnable()
    {
        ableToCollide = true;
        if (CompareTag("CraneDestination") && meshRenderer != null)
            meshRenderer.material = outsideColor; // Reset the color of the crane destination to red when enabled
    }

    /// <summary>
    /// Coroutine to prevent multiple collisions from being counted within a short time frame.
    /// It increments the collision count, disables further collisions for a set cooldown period, and then re-enables collision detection.
    /// </summary>
    /// <returns></returns>
    IEnumerator ResetCollision()
    {
        collisions++;
        ableToCollide = false;
        yield return new WaitForSeconds(collisionCooldown);
        ableToCollide = true;
        collisionCoroutine = null;
    }

    void OnTriggerEnter(Collider other)
    {
        // CRANE MOVEMENT
        if (other.name == "Load" && CompareTag("CraneDestination"))
        {
            // Check if the load has reached default position and if the crane is toggling between practice and operation mode
            if (name == "ResetCheck" && craneSequence.isTogglingMode)
            {
                craneSequence.isTogglingMode = false;
                craneSequence.ResetStats();
                Events.Instance.StopMovement();
                craneSequence.startButton.interactable = true;
                craneSequence.stopButton.interactable = true;
            }
        }
        else if (other.CompareTag("Crane"))
        {
            Events.Instance.StopMovement();
        }
        /* For physics-based rope
        if (other.CompareTag("Rope") && gameObject.name == "RopeGone")
        {
            // When the rope is goes up past a certain point, the rope mesh renderer is disabled to make it invisible.
            MeshRenderer ropeRenderer = other.GetComponent<MeshRenderer>();
            MeshRenderer ropeChildRenderer = other.transform.GetChild(0).GetComponent<MeshRenderer>();
            ropeRenderer.enabled = false;
            ropeChildRenderer.enabled = false;
        }*/

        // LOAD AND GEAR CHECKER
        if (gameObject.name == "CraneOpZoneCheck" && other.CompareTag("Player"))
            loadSelector.navigation.enabled = false;
    }

    void OnTriggerExit(Collider other)
    {
        // CRANE MOVEMENT
        /* For physics-based rope
        if (other.CompareTag("Rope") && gameObject.name == "RopeGone")
        {
            // When the rope is goes down past a certain point, the rope mesh renderer is enabled to make it visible again.
            MeshRenderer ropeRenderer = other.GetComponent<MeshRenderer>();
            MeshRenderer ropeChildRenderer = other.transform.GetChild(0).GetComponent<MeshRenderer>();
            ropeRenderer.enabled = true;
            ropeChildRenderer.enabled = true;
        }*/
        if ((other.name == "LoadTop" || other.name == "LoadBottom") && CompareTag("CraneDestination"))
            // Indicate that the load is no longer in position and change the color of the crane destination to red.
            meshRenderer.material = outsideColor;
    }

    void OnTriggerStay(Collider other)
    {
        // CRANE MOVEMENT
        /* For physics-based rope
        if (other.CompareTag("Rope") && gameObject.name == "HoistUp")
        {
            CraneHoistMove craneHoistMove = GameObject.Find("hoist").GetComponent<CraneHoistMove>();
            craneHoistMove.isHoistUp = true;
        }*/
        if (other.name == "Load" && CompareTag("CraneDestination"))
        {
            // Check if the load has reached default position and if the crane is toggling between practice and operation mode
            if (name == "ResetCheck" && craneSequence.isTogglingMode)
            {
                craneSequence.isTogglingMode = false;
                craneSequence.ResetStats();
                Events.Instance.StopMovement();
                craneSequence.startButton.interactable = true;
                craneSequence.stopButton.interactable = true;
            }
        }
        else if ((other.name == "LoadBottom" || other.name == "LoadTop") && CompareTag("CraneDestination"))
        {
            if (name == "ResetCheck")
                return;

            bool isFinalTarget = SignalmanManager.Instance.currentTargetIndex >= SignalmanManager.Instance.currentTargets.Length - 1;
            bool matchesStage = other.name == "LoadBottom" ? isFinalTarget : !isFinalTarget;
            if (!matchesStage)
                return;

            meshRenderer.material = insideColor;

            if (!craneSequence.isCraneMoving)
            {
                bool settled = pivot == null || pivot.SwingAmount < 1f;
                if (settled)
                {
                    Rigidbody rb = other.attachedRigidbody;
                    Vector3 loadPoint = rb != null ? rb.worldCenterOfMass : other.bounds.center;
                    Vector3 diff = transform.position - loadPoint;
                    diff.y = 0f;

                    craneSequence.CalculatePlacement(diff.magnitude);
                    SignalmanManager.Instance.NextArea();
                }
            }
        }

        if (gameObject.name == "CraneOpZoneCheck" && other.CompareTag("Player"))
            loadSelector.navigation.enabled = false;
    }
}