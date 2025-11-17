using UnityEngine;   // Funcions bàsiques de Unity

public class ContactGestureRouter : MonoBehaviour
{
    public UIStateController uiState;  // Referència al controlador d’estats (Idle, Gesture, ContactCard)
    public ContactPager pager;         // Referència al sistema de pàgines de contactes

    // Crida això quan el gest sigui “polze lliscant a l'esquerra sobre index”
    public void OnThumbSwipeLeft()
    {
        // Ens assegurem que estem en mode targeta de contacte
        uiState.SetState(AppState.ContactCard);

        // Anar a la pàgina anterior de l’adress book
        pager.PreviousPage();
    }

    // Crida això quan el gest sigui “polze lliscant a la dreta sobre index”
    public void OnThumbSwipeRight()
    {
        // Ens assegurem que estem en mode targeta de contacte
        uiState.SetState(AppState.ContactCard);

        // Anar a la pàgina següent de l’adress book
        pager.NextPage();
    }
}
