using System.Collections.Generic;
using UnityEngine;

/// <summary>HCI 2026-12 review helper: jumps a running chemistry practical to states worth a screenshot (SalShots "call:").</summary>
public static class SalShotSetups
{
    static NaphthalenePracticalSession App => Object.FindFirstObjectByType<NaphthalenePracticalSession>();

    /// <summary>Guided run at the heating step with the thermometer clamped and the stirrer in place.</summary>
    public static void ChemistryHeating()
    {
        var app = App;
        app.Begin(PracticalMode.Guided);
        app.ui.CloseStudy();
        app.preparation.clamped = app.preparation.immersed = app.preparation.stirrer = true;
        app.steps.GoTo("heat");
        app.Focus("Sample");
    }

    /// <summary>Result page for two sample trials (the page itself, not a scored run).</summary>
    public static void ChemistryResults()
    {
        var app = App;
        var notebook = new PracticalNotebook
        {
            mode = "Guided", workflow = app.Definition.workflow, meanPoint = 80.7f,
            conclusion = "The mean is consistent with the reference when technique is controlled.",
            feedback = "Careful technique: slow heating, regular stirring and a prompt observation.",
            trials = new List<PracticalTrial>
            {
                new PracticalTrial { number = 1, completed = true, enteredOnset = "80.2", enteredCompletion = "81.2" },
                new PracticalTrial { number = 2, completed = true, enteredOnset = "80.4", enteredCompletion = "81.0" }
            }
        };
        app.ui.ShowResults(notebook);
    }
}
