
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class VRUINavigation : MonoBehaviour
{
    [Header("UI References")]
    public Canvas mainCanvas;

    [Header("Navigation Order")]
    public List<Selectable> uiOptions =
        new List<Selectable>();

    [Header("Highlight Settings")]
    public Color highlightColor = Color.yellow;

    private InputDevice leftController;
    private InputDevice rightController;

    private bool previousX;
    private bool previousY;
    private bool previousA;

    private int selectedIndex = -1;
    private Selectable selectedOption;
    private ColorBlock originalColors;

    void Start()
    {
        // Automatically find buttons if list is empty.
        if (uiOptions.Count == 0 && mainCanvas != null)
        {
            uiOptions.AddRange(
                mainCanvas.GetComponentsInChildren
                    <Selectable>(true)
            );
        }

        Navigate(1);
    }

    void Update()
    {
        if (!leftController.isValid)
        {
            leftController =
                InputDevices.GetDeviceAtXRNode(
                    XRNode.LeftHand);
        }

        if (!rightController.isValid)
        {
            rightController =
                InputDevices.GetDeviceAtXRNode(
                    XRNode.RightHand);
        }

        // X button - left controller
        bool xPressed = ReadButton(
            leftController,
            CommonUsages.primaryButton);

        // Y button - left controller
        bool yPressed = ReadButton(
            leftController,
            CommonUsages.secondaryButton);

        // A button - right controller
        bool aPressed = ReadButton(
            rightController,
            CommonUsages.primaryButton);

        // Previous option
        if (xPressed && !previousX)
            Navigate(-1);

        // Next option
        if (yPressed && !previousY)
            Navigate(1);

        // Activate selected option
        if (aPressed && !previousA)
            ActivateSelected();

        previousX = xPressed;
        previousY = yPressed;
        previousA = aPressed;

        // Skip buttons that become unavailable.
        if (!IsAvailable(selectedOption))
            Navigate(1);
    }

    private bool ReadButton(
        InputDevice device,
        InputFeatureUsage<bool> usage)
    {
        return device.isValid &&
               device.TryGetFeatureValue(
                   usage, out bool pressed) &&
               pressed;
    }

    private bool IsAvailable(Selectable option)
    {
        return option != null &&
               option.isActiveAndEnabled &&
               option.IsInteractable();
    }

    private void Navigate(int direction)
    {
        if (uiOptions.Count == 0)
            return;

        int index = selectedIndex;

        if (index < 0)
            index = direction > 0 ? -1 : 0;

        for (int i = 0; i < uiOptions.Count; i++)
        {
            index = (index + direction +
                uiOptions.Count) % uiOptions.Count;

            if (IsAvailable(uiOptions[index]))
            {
                SelectOption(index);
                return;
            }
        }

        ClearHighlight();
        selectedIndex = -1;
    }

    private void SelectOption(int index)
    {
        ClearHighlight();

        selectedIndex = index;
        selectedOption = uiOptions[index];

        originalColors = selectedOption.colors;

        ColorBlock colors = originalColors;

        colors.normalColor = highlightColor;
        colors.highlightedColor = highlightColor;
        colors.selectedColor = highlightColor;
        colors.pressedColor = highlightColor;

        selectedOption.colors = colors;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                selectedOption.gameObject);
        }
    }

    private void ActivateSelected()
    {
        if (!IsAvailable(selectedOption))
            return;

        if (selectedOption is Button button)
        {
            button.onClick.Invoke();
        }
        else if (selectedOption is Toggle toggle)
        {
            toggle.isOn = !toggle.isOn;
        }
        else if (EventSystem.current != null)
        {
            ExecuteEvents.Execute(
                selectedOption.gameObject,
                new BaseEventData(EventSystem.current),
                ExecuteEvents.submitHandler);
        }
    }

    private void ClearHighlight()
    {
        if (selectedOption != null)
        {
            selectedOption.colors = originalColors;

            if (EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject
                    == selectedOption.gameObject)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        selectedOption = null;
    }

    void OnDisable()
    {
        ClearHighlight();
    }
}
