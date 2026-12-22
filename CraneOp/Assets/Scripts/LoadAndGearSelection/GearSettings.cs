using UnityEngine;

public enum GearType {Shackle, Hook, Sling, Other};
public class GearSettings : MonoBehaviour
{
    public GearType gearType;
    [SerializeField] Renderer[] meshRenderers;
    [SerializeField] Material[][] originals;   // original materials for each renderer

    [Header("Script References")]
    [SerializeField] LoadSelector loadSelector;

    void Awake()
    {
        if (loadSelector == null)
            loadSelector = FindAnyObjectByType<LoadSelector>();
            if (loadSelector == null) Debug.LogError("loadSelector not found", this);
        // Store the original materials for each renderer to allow for unhighlighting later
        originals = new Material[meshRenderers.Length][];
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            if (meshRenderers[i] != null)
            {
                originals[i] = meshRenderers[i].sharedMaterials;
            }
            else
            {
                Debug.LogWarning("Renderer at index " + i + " is not assigned in the inspector.");
            }
        }
    }

    /// <summary>
    /// Set the highlight or unhightlight state of the gear.
    /// </summary>
    /// <param name="highlighting"></param>
    public void HighlightUnhighlight(bool highlighting)
    {
        if (highlighting)
        {
            foreach (Renderer r in meshRenderers)
            {
                if (r == null) continue;

                // Get the current array of materials
                Material[] current = r.sharedMaterials;

                // skip if already highlighted, so repeated calls don't keep stacking it
                if (current.Length > 0 && current[current.Length - 1] == loadSelector.highlightMaterial) continue;

                // Create a new array and make its length 1 longer than the current
                Material[] withHighlight = new Material[current.Length + 1];
                current.CopyTo(withHighlight, 0); // Get the current array and add to the front (index 0) of the new array
                withHighlight[current.Length] = loadSelector.highlightMaterial; // Set the last material to the highlight material
                r.sharedMaterials = withHighlight;
            }
        }
        else
        {
            for (int i = 0; i < meshRenderers.Length; i++)
            {
                if (meshRenderers[i] == null || originals[i] == null) continue;
                meshRenderers[i].sharedMaterials = originals[i];
            }
        }
    }
}