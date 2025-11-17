// Enumeration of the 3 states used in the first version of the UI
public enum AppState
{
    Idle,          // State 1: Waiting, shows AddressBookButton + LED
    Gesture,       // State 2: Gesture detected, shows AddressBookButton + LED
    ContactCard    // State 3: Shows the contact card (NO button + NO LED)
}