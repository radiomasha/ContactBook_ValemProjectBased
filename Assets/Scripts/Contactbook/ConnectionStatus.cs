using UnityEngine;     // Basic Unity features
using UnityEngine.UI;  // Needed because we use UI Image components

public class ConnectionStatus : MonoBehaviour
{
    public Image indicator;  // Reference to the small LED image next to the address-book icon

    // Colors for the two remaining states
    public Color checkingColor = Color.red;    // LED is red when checking
    public Color connectedColor = Color.green; // LED is green when connected

    // Enumeration with only 2 states now
    public enum Status
    {
        Checking,   // System is checking the connection
        Connected   // Connection successful
    }

    private Status currentStatus = Status.Checking; // Default value when starting

    void Awake()
    {
        // If the indicator wasn't assigned manually, try to find it automatically
        if (indicator == null)
        {
            var t = transform.Find("ConnectionIndicator");  // Look for a child named "ConnectionIndicator"
            if (t != null)
                indicator = t.GetComponent<Image>();        // Get the Image component from that child
        }
    }

    void Start()
    {
        SetStatus(Status.Checking);   // Start by showing the "checking" status
    }

    public void SetStatus(Status newStatus)
    {
        currentStatus = newStatus;   // Store the new state internally

        if (indicator == null)       // If somehow the LED is missing, stop safely
            return;

        // Apply LED color
        switch (newStatus)
        {
            case Status.Checking:
                indicator.color = checkingColor;  // Red LED
                break;

            case Status.Connected:
                indicator.color = connectedColor; // Green LED
                break;
        }
    }
}
