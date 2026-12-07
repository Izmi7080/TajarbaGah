using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12 (Phase 3: predict before observing).
/// Guided: the teaching board asks for a prediction when heating starts and shows what was seen afterwards.
/// Assessment: a small card beside the bench asks the same question once; the experiment keeps running, and the
/// result page compares the prediction with the readings.
/// </summary>
public partial class PracticalUIController
{
    RectTransform predictCard;
    Text predictQuestion;
    string prediction;
    int predictionTrial;

    string PredictQuestion => session.IsBoiling
        ? "Predict: once bubbles stream steadily, will the temperature keep rising or stay almost the same?"
        : "Predict: will " + session.Definition.chemicalName.ToLowerInvariant() + " melt at one exact temperature or over a small range?";

    string PredictAnswer => session.IsBoiling
        ? "You saw it: while the liquid boils, the temperature stays almost the same. That steady value is the boiling point."
        : "You saw it: a pure solid melts over a small range, from the first drop of liquid to the last crystal. Record both ends.";

    string[] PredictChoices => session.IsBoiling ? new[] { "Keep rising", "Stay almost the same" } : new[] { "One exact temperature", "A small range" };
    int PredictCorrect => 1;

    /// <summary>Board note for the current step in Guided, or null.</summary>
    internal string GuidedNote()
    {
        if (!session.steps.ShowHints || !session.At("heat")) return null;
        var s = session.Simulation;
        bool seen = session.IsBoiling ? s.HasRequiredObservations : s.onset.captured && s.completion.captured;
        return seen ? PredictAnswer : PredictQuestion;
    }

    void RefreshPrediction()
    {
        bool ask = !session.steps.ShowHints && session.At("heat") && !PageVisible && !session.IsPaused && prediction == null;
        if (ask && predictCard == null) BuildPredictCard();
        if (predictCard != null && predictCard.gameObject.activeSelf != ask) predictCard.gameObject.SetActive(ask);
        if (benchGuide.Board != null) benchGuide.Board.SuppressDock = ask;
    }

    void BuildPredictCard()
    {
        predictCard = Card("Prediction", run, new Vector2(.012f, .58f), new Vector2(BenchLeft - .012f, .86f), Navy);
        PracticalUiStyle.Edge(predictCard.GetComponent<Image>());
        predictQuestion = Label(predictCard, PredictQuestion, new Vector2(.06f, .44f), new Vector2(.94f, .96f), 21);
        predictQuestion.resizeTextForBestFit = true;
        predictQuestion.resizeTextMinSize = 15;
        predictQuestion.resizeTextMaxSize = 21;
        for (int i = 0; i < 2; i++)
        {
            int choice = i;
            Button(predictCard, PredictChoices[i], new Vector2(.05f, i == 0 ? .24f : .04f), new Vector2(.95f, i == 0 ? .40f : .20f),
                () => { prediction = PredictChoices[choice]; predictionTrial = session.TrialNumber; RefreshPrediction(); }, 19);
        }
    }

    /// <summary>Line for the result page: the student's prediction against what the readings show.</summary>
    string PredictionSummary()
    {
        if (prediction == null) return "";
        bool right = prediction == PredictChoices[PredictCorrect];
        return "\n\nYour prediction: " + prediction + (right ? " — correct. " : " — the readings show otherwise. ") + PredictAnswer.Replace("You saw it: ", "");
    }

    void ResetPrediction() { prediction = null; predictionTrial = 0; if (predictCard != null) predictCard.gameObject.SetActive(false); }
}
