using UnityEngine;   // Required for basic Unity engine functionality

public class UIStateController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject idlePanel;          // Panel for Frame 1 (Idle screen)
    public GameObject gesturePanel;       // Panel for Frame 2 (Gesture detected)
    public GameObject contactCardPanel;   // Panel for Frame 3 (Contact card, no buttons)

    [Header("Top-right UI")]
    public GameObject addressBookRoot;    // Parent object containing the AddressBookButton + LED

    private AppState currentState = AppState.Idle;  // Variable that stores the current UI state

    void Start()
    {
        SetState(AppState.Idle);          // When the scene loads, start in the Idle state
    }

    public void SetState(AppState newState)
    {
        currentState = newState;          // Update the internal state value

        // Activate Idle panel only if this state is Idle
        idlePanel.SetActive(newState == AppState.Idle);

        // Activate Gesture panel only if this state is Gesture
        gesturePanel.SetActive(newState == AppState.Gesture);

        // Activate ContactCard panel only if this state is ContactCard
        contactCardPanel.SetActive(newState == AppState.ContactCard);

        // Top-right button + LED are visible ONLY in Idle or Gesture
        bool showTopRight = (newState == AppState.Idle || newState == AppState.Gesture);

        // If the top-right UI exists, set it active or inactive
        if (addressBookRoot != null)
            addressBookRoot.SetActive(showTopRight);
    }

    // Temporary keyboard testing helper
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
            SetState(AppState.Idle);        // Press "1" → Idle

        if (Input.GetKeyDown(KeyCode.Alpha2))
            SetState(AppState.Gesture);     // Press "2" → Gesture

        if (Input.GetKeyDown(KeyCode.Alpha3))
            SetState(AppState.ContactCard); // Press "3" → Contact Card
    }
}

