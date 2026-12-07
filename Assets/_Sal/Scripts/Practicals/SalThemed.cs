using UnityEngine;
using UnityEngine.UI;

/// <summary>HCI 2026-12. Keeps one UI graphic in its SalTheme role colour, following Light/Dark changes live.</summary>
[DisallowMultipleComponent]
public sealed class SalThemed : MonoBehaviour
{
    Graphic target;
    SalTheme.Role role;
    bool bound;

    internal void Bind(Graphic graphic, SalTheme.Role colourRole)
    {
        target = graphic;
        role = colourRole;
        bound = true;
        Refresh();
    }

    internal void SetRole(SalTheme.Role colourRole)
    {
        role = colourRole;
        Refresh();
    }

    void OnEnable()
    {
        SalTheme.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => SalTheme.Changed -= Refresh;

    void Refresh()
    {
        if (!bound || target == null) return;
        var colour = SalTheme.Get(role);
        // Text keeps its own alpha rules; images take the role colour as is.
        target.color = colour;
    }
}
