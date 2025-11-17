using System.Collections.Generic;      // Per poder utilitzar List<>
using UnityEngine;                     // Funcions bàsiques de Unity

public class ContactPager : MonoBehaviour
{
    public List<GameObject> pages;     // Llista de panells de contactes (pàgina 0, 1, 2, ...)

    private int currentIndex = 0;      // Índex de la pàgina actual

    void Start()
    {
        ShowCurrentPage();             // En iniciar, mostrar la pàgina actual (normalment la 0)
    }

    public void NextPage()
    {
        if (pages.Count == 0)          // Si no hi ha pàgines, no fem res
            return;

        currentIndex++;                // Anem a la següent pàgina

        if (currentIndex >= pages.Count)  // Si passem del final
            currentIndex = pages.Count - 1; // Ens quedem a l’última

        ShowCurrentPage();             // Actualitzem la UI
    }

    public void PreviousPage()
    {
        if (pages.Count == 0)          // Si no hi ha pàgines, no fem res
            return;

        currentIndex--;                // Anem a la pàgina anterior

        if (currentIndex < 0)          // Si baixem de la primera
            currentIndex = 0;          // Ens quedem a la primera

        ShowCurrentPage();             // Actualitzem la UI
    }

    private void ShowCurrentPage()
    {
        // Activar només la pàgina actual, desactivar la resta
        for (int i = 0; i < pages.Count; i++)
        {
            bool isCurrent = (i == currentIndex); 
            pages[i].SetActive(isCurrent); 
        }
    }
}
