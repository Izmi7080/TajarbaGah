using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12 (Phase 5): while heating, a live close-up of the thermometer sits beside the main view of the sample, so the
/// student can watch the sample change and read the thermometer at the same moment, as at a real bench. The student
/// reads the scale; nothing is read out for them.
/// </summary>
public partial class PracticalUIController
{
    RectTransform thermometerInset;
    RawImage thermometerInsetImage;
    Camera thermometerCamera;
    RenderTexture thermometerTexture;

    void BuildThermometerInset()
    {
        thermometerInset = Card("Thermometer close-up", run, new Vector2(.012f, .60f), new Vector2(BenchLeft - .012f, .865f), Navy);
        PracticalUiStyle.Edge(thermometerInset.GetComponent<Image>());
        var title = Label(thermometerInset, "Thermometer · live", new Vector2(.05f, .83f), new Vector2(.95f, .98f), 18);
        title.color = SalTheme.Get(SalTheme.Role.Muted);
        thermometerInsetImage = Raw(thermometerInset, "Thermometer view", new Vector2(.03f, .04f), new Vector2(.97f, .83f));
        thermometerTexture = new RenderTexture(512, 300, 16) { name = "Thermometer close-up" };
        thermometerInsetImage.texture = thermometerTexture;
        var main = session.cameraDirector.cam;
        var go = new GameObject("Thermometer close-up camera");
        go.transform.SetParent(session.transform, false);
        thermometerCamera = go.AddComponent<Camera>();
        thermometerCamera.CopyFrom(main);
        thermometerCamera.targetTexture = thermometerTexture;
        thermometerCamera.rect = new Rect(0, 0, 1, 1);
        thermometerCamera.depth = main.depth - 1;
        thermometerCamera.enabled = false;
        thermometerInset.gameObject.SetActive(false);
    }

    void RefreshThermometerInset()
    {
        bool show = session.At("heat") && !PageVisible && !session.IsPaused && session.preparation.clamped
            && session.cameraDirector.CurrentAnchorName != "Thermometer" && (session.steps.ShowHints || prediction != null);
        if (show && thermometerInset == null) BuildThermometerInset();
        if (thermometerInset == null) return;
        if (thermometerInset.gameObject.activeSelf != show) thermometerInset.gameObject.SetActive(show);
        thermometerCamera.enabled = show;
        if (!show) return;
        if (benchGuide.Board != null) benchGuide.Board.SuppressDock = true;
        var t = session.thermometer;
        var centre = t.TransformPoint(new Vector3(0, .065f + .22f * session.Simulation.thermometer / 100f, -.006f));
        var position = centre + t.rotation * new Vector3(0, .01f, -.23f);
        thermometerCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(centre - position, Vector3.up));
        thermometerCamera.fieldOfView = session.IsBoiling ? 16f : 14f;
        thermometerCamera.aspect = 512f / 300f;
    }

    void ReleaseThermometerInset()
    {
        if (thermometerTexture != null) { thermometerTexture.Release(); Destroy(thermometerTexture); }
    }
}
