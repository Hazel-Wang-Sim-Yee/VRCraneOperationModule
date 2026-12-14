/*
    This script us used to play animations in the game.
    Currently it only uses toggle but you may use bool, int, etc. by creating more functions.
*/
using UnityEngine;

public class AnimationPlayer : MonoBehaviour
{
    [SerializeField] Animator animator;

    /// <summary>
    /// Play an animation by triggering it with its toggle name
    /// </summary>
    /// <param name="toggleName"></param>
    public void PlayAnimationViaToggle(string toggleName)
    {
        animator.SetTrigger(toggleName);
    }
    
    /// <summary>
    /// Play an animation by triggering it with its trigger name and integer
    /// </summary>
    /// <param name="parameterName"></param>
    /// <param name="index"></param>
    public void PlayAnimationViaInt(string parameterName, int index)
    {
        animator.SetInteger(parameterName, index);
    }
    
    void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
        if (animator == null)
            Debug.LogWarning("Animator not found. Ensure that one is assigned if needed.");
    }
}
