/*
    This script is used to manage the state of the controller buttons in the UI.
    It changes the color of the button when it is pressed and disables other buttons to prevent multiple movements at once.
    It also listens for events that indicate movement in different directions and toggles the button state accordingly.
*/
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class ControllerState : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Colour")]
    [SerializeField] Color activeColor;
    [SerializeField] Color inactiveColor;

    [Header("Button Settings")]
    [SerializeField] Button button;
    public bool isButtonPressed = false;
    private string buttonName;
    [SerializeField] List<ControllerState> otherButtonStates;

    [Header("Audio Settings")]
    [SerializeField] AudioClip craneMoveAudio;
    [SerializeField] AudioSource audioSource;

    [Header("Script References")]
    CraneSequence craneSequence;
    CraneHoistMove craneHoistMove;

    void Start()
    {
        craneSequence = FindAnyObjectByType<CraneSequence>();
        craneHoistMove = FindAnyObjectByType<CraneHoistMove>();
        Events.Instance.onStopMovement += ResetState;
        buttonName = gameObject.name;
        if (button == null) button = GetComponent<Button>();
    }
    
    /// <summary>
    /// Triggered when the player holds down a button.
    /// It checks if there are any other active holding buttons. If there isn't it find invoke the respective button based on its name.
    /// Update the button colour, set the craneSequence moving state and check if the trainee held down the correct button.
    /// Plays the crane moving sound effects.
    /// </summary>
    /// <param name="e"></param>
    public void OnPointerDown(PointerEventData e)
    {
        if (!craneSequence.firstButtonPressed) craneSequence.firstButtonPressed = true;
        foreach (ControllerState state in otherButtonStates)
            if (state.isButtonPressed)
                return;
        if (isButtonPressed || !button.interactable) return;
        isButtonPressed = true;
        switch (buttonName)
        {
            case "East":  Events.Instance.MoveEast();  break;
            case "West": Events.Instance.MoveWest(); break;
            case "North": Events.Instance.MoveNorth(); break;
            case "South":  Events.Instance.MoveSouth();  break;
            case "Up":    Events.Instance.HoistUp();   break;
            case "Down":  Events.Instance.HoistDown(); break;
        }
            
        UpdateButtonColor();
        craneSequence.SetCraneMovingState(true);
        SignalmanManager.Instance.CheckSignal(buttonName);

        if (audioSource.clip != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }
        audioSource.clip = craneMoveAudio;
        audioSource.volume = 1f;
        audioSource.Play();
    }

    /// <summary>
    /// Check if the button is being held. If it is, reset everything when they release the button.
    /// </summary>
    /// <param name="e"></param>
    public void OnPointerUp(PointerEventData e)
    {
        if (!isButtonPressed) return;
        isButtonPressed = false;
        Events.Instance.StopMovement();
        UpdateButtonColor();
        craneSequence.SetCraneMovingState(false);
        audioSource.Stop();
        audioSource.clip = null;
        audioSource.volume = 0f;
    }

    /// <summary>
    /// Updates the color of the button based on its state (pressed or not pressed).
    /// If the button is pressed, it sets the color to activeColor; otherwise, it sets it to inactiveColor.
    /// This is used to provide visual feedback to the user about the button's state.
    /// </summary>
    void UpdateButtonColor()
    {
        Image image = GetComponent<Image>();

        if (image == null)
            return;

        image.color = isButtonPressed ? activeColor : inactiveColor;
    }

    /// <summary>
    /// Reset the state of the button.
    /// Reset the bool, stop playing the movement sfx, update the button colour and reset the moving state in craneSequence.
    /// </summary>
    void ResetState()
    {
        isButtonPressed = false;
        GetComponent<Image>().color = inactiveColor;
        audioSource.clip = null;
        audioSource.Stop();
        craneSequence.SetCraneMovingState(false);
    }
}
