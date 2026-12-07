// INTEGRATION (Tajarbagah): ported with NaphthaleneUsabilityValidation, which runs it after the naphthalene checks.
using System;
using System.Collections;
using System.Linq;
using UnityEngine;

public static class AllPracticalValidation
{
    public static void Models(Action<bool,string> check)
    {
        foreach(var id in PracticalDefinitions.AssignedIds)
        {
            var definition=PracticalDefinitions.Load(id);definition.ValidateForLaunch();
            var sim=definition.CreateSimulation();sim.lit=true;
            check((sim is BoilingSimulation)==(definition.workflow==PracticalWorkflow.Boiling),"Dedicated thermal model selected: "+id);
            for(int i=0;i<5000&&!sim.HasRequiredObservations;i++)
            {
                sim.Stir();sim.SetHeat(sim.bath<sim.settings.slowHeatingTemperature?sim.settings.warmingRate/sim.settings.maximumHeatingRate:sim.settings.gentleRate/sim.settings.maximumHeatingRate);sim.Tick(.1f);
                if(sim.onsetTime>=0&&!sim.onset.captured)sim.Capture(true);
                if(sim is MeltingSimulation&&sim.endTime>=0&&!sim.completion.captured)sim.Capture(false);
            }
            check(sim.HasRequiredObservations&&sim.onset.temperature>=definition.thermal.referenceMinimum&&sim.onset.temperature<=definition.thermal.referenceMaximum,"Careful model reading matches this chemical's reference region: "+id);
            check(sim.Score(sim.onset.temperature,sim.completion.temperature,true)==100,"Careful model scores reproducibly: "+id);
            var restored=ThermalSnapshot.Capture(sim).Restore(definition);
            check(restored.GetType()==sim.GetType()&&restored.onset.temperature==sim.onset.temperature,"Thermal save restores type and captured values: "+id);
            if(sim is BoilingSimulation)
            {
                bool rejected=false;try{sim.Capture(false);}catch(InvalidOperationException){rejected=true;}
                check(rejected&&!sim.completion.captured&&sim.onset.kind=="continuous-bubbles","Boiling never invents a final-melting observation: "+id);
            }
        }
    }
    public static IEnumerator Run(Action<bool,string> check,Action<NaphthalenePracticalSession,string> snapshot,bool includeNaphthalene=false)
    {
        var app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();
        foreach(var id in PracticalDefinitions.AssignedIds.Skip(includeNaphthalene?0:1))
        {
            app.Menu();app.SelectExperiment(id);yield return null;yield return null;
            app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();
            while(app==null||app.ui.CanvasRoot==null){yield return null;app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();}
            check(app.Definition.experimentId==id,"Menu loads the selected experiment in the shared scene: "+id);
            app.Begin(PracticalMode.Guided);app.ui.CloseStudy();yield return null;
            check((app.Simulation is BoilingSimulation)==app.IsBoiling,"Runtime uses the correct model: "+id);
            for(int trial=1;trial<=2;trial++)
            {
                var routine=RunTrial(app,trial==1,check,snapshot,id);
                while(routine.MoveNext())yield return routine.Current;
                app.Draft.t1=app.Simulation.onset.temperature.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
                app.Draft.t2=app.IsBoiling?"":app.Simulation.completion.temperature.ToString("F1",System.Globalization.CultureInfo.InvariantCulture);
                app.Draft.initialAppearance=app.IsBoiling?"Clear liquid":"White solid";app.Draft.onsetDescription=app.IsBoiling?"Continuous stream from the capillary":"First liquid appeared";app.Draft.completionDescription=app.IsBoiling?"":"No solid remained";
                app.Draft.result="Two readings were recorded.";app.Draft.conclusion="The mean is consistent with the reference when technique is controlled.";app.Draft.reflection="Heat gently and stir continuously.";
                if(trial==1)
                {
                    var repeat=app.ui.CanvasRoot.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name=="Save Trial 1 and start Trial 2");
                    check(repeat.interactable&&app.DocumentOpen,"Trial one review opens with a visible repeat action: "+id);
                    repeat.onClick.Invoke();
                    check(app.TrialNumber==2&&app.CompletedTrials.Count==1,"Trial one archived before a fresh second run: "+id);
                }
                else check(app.SubmitWorkbook().Length==0&&app.ShowingResults,"Two-trial workbook submits: "+id);
            }
            check(app.LastNotebook.trials.Count==2&&app.LastNotebook.score==100,"Two real trials and reproducible score retained: "+id);
            check(Mathf.Abs(app.LastNotebook.meanPoint-app.Definition.thermal.onsetTemperature)<2,"Mean uses this chemical's readings: "+id);
            if(app.IsBoiling)check(app.LastNotebook.trials.All(t=>t.observationFormat=="continuous-bubbles-v1"&&!t.completion.captured),"Boiling notebook contains two bubble observations, no melting range: "+id);
            snapshot(app,"Validation/"+id+"-Results.png");
            app.Begin(PracticalMode.Assessment);yield return null;
            check(!app.steps.ShowHints&&app.RequiredTrials==2,"Assessment hides guidance and still requires two trials: "+id);
            if(app.IsBoiling)
            {
                Place(app,"capillary","SealCapillary",check);while(app.Busy||Moving(app))yield return null;
                app.ChooseAssessmentTask("sample");yield return null;
                while(!app.CanInteract)yield return null;
                app.AddLiquidDrop();while(!app.CanInteract)yield return null;
                app.AddLiquidDrop();while(!app.CanInteract)yield return null;
                app.AcceptLiquid();
                check(app.preparation.sample&&app.preparation.liquidFraction<.3f&&!app.preparation.beaker,"Assessment accepts a student's smaller liquid quantity before bath assembly: "+id);
            }
            app.RetryHeating();yield return null;
            while(!app.CanInteract)yield return null;
            app.Action();while(!app.At("heat"))yield return null;
            app.Mark(true);if(!app.IsBoiling)app.Mark(false);
            check(app.Simulation.onset.captured&&!app.Simulation.IsTimely(app.Simulation.onset),"Assessment permits an early observation for later feedback: "+id);
            while(!app.At("shutdown")||!app.CanInteract)yield return null;
            app.Action();while(!app.At("notebook"))yield return null;
            app.Submit(app.Simulation.onset.temperature.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),app.IsBoiling?"":app.Simulation.completion.temperature.ToString("F1",System.Globalization.CultureInfo.InvariantCulture),"This was an early observation and requires a careful repeat.");
            check(app.ShowingResults&&app.LastNotebook.score<100,"Assessment mistakes produce technique feedback: "+id);
        }
    }
    static IEnumerator RunTrial(NaphthalenePracticalSession app,bool assemble,Action<bool,string> check,Action<NaphthalenePracticalSession,string> snapshot,string id)
    {
        if(assemble)
        {
            if(!app.IsBoiling){Place(app,"tripod","PlaceTripod",check);while(Moving(app))yield return null;Place(app,"gauze","PlaceGauze",check);while(Moving(app))yield return null;}
            Place(app,"beaker","PlaceBeaker",check);while(!app.At("water"))yield return null;
            Place(app,"beaker","FillAtSink",check);while(Moving(app))yield return null;app.ToggleTap();app.waterFill.Tick(4,app.WaterSettings,true);app.ToggleTap();yield return null;
            Place(app,"beaker","PlaceBeaker",check);
        }
        while(!app.At("seal"))yield return null;Place(app,"capillary","SealCapillary",check);while(app.Busy||Moving(app))yield return null;
        while(!app.At("sample"))yield return null;
        if(app.IsBoiling)
        {
            yield return null;while(!app.CanInteract)yield return null;
            for(int i=0;i<4;i++){app.AddLiquidDrop();while(!app.CanInteract)yield return null;}
            while(!app.At("invert"))yield return null;Place(app,"capillary","InvertCapillary",check);
        }
        else
        {
            Place(app,"sample","LoadSample",check);while(!app.At("grind"))yield return null;Place(app,"pestle","PlacePestle",check);while(!app.CanUseTool)yield return null;
            app.SetToolHeld(true);while(app.preparation.grind<app.GrindingTarget)yield return null;app.SetToolHeld(false);
            while(!app.At("pack"))yield return null;
            while(app.preparation.sampleHeightMm<app.SampleSettings.minimumColumnMm){Place(app,"capillary","CollectPowder",check);while(!app.CanInteract)yield return null;app.PackTube();while(app.Busy)yield return null;}
        }
        while(!app.At("attach")||!app.CanInteract)yield return null;
        if(app.IsBoiling)
        {
            Physics.SyncTransforms();var item=app.items.Single(b=>b.id=="fusion").item;var point=(Vector2)app.cameraDirector.cam.WorldToScreenPoint(item.GetComponent<Collider>().bounds.center);
            app.drag.WorldPointerDown(point);app.drag.WorldPointerMove(point+new Vector2(20,0));
            check(app.drag.HeldItem==item,"Fusion tube remains directly draggable with its capillary inside: "+id);app.drag.Cancel();while(Moving(app))yield return null;
        }
        Place(app,app.IsBoiling?"fusion":"capillary",app.IsBoiling?"AttachFusion":"AttachCapillary",check);while(!app.CanInteract)yield return null;app.Action();while(app.Busy)yield return null;
        while(!app.At("immerse")||!app.CanInteract)yield return null;Place(app,"thermometer","ClampThermometer",check);while(!app.CanInteract)yield return null;
        app.thermometer.position=new Vector3(app.thermometer.position.x,app.immersedRootY,app.thermometer.position.z);
        check(app.DepthValid,"Bulb, sample and opening fit the water bath: "+id);app.Action();
        while(!app.At("ignite")||!app.CanInteract)yield return null;app.Action();while(!app.At("heat")||!app.CanInteract)yield return null;
        Place(app,"stirrer","PlaceStirrer",check);while(Moving(app))yield return null;
        if(id==PracticalDefinitions.DefaultId&&app.TrialNumber==1)
        {
            var hold=app.ui.CanvasRoot.GetComponentsInChildren<PracticalHoldControl>().Single(h=>h.name=="Hold Stir");
            var left=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){pointerId=1};
            var right=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current){pointerId=2};
            hold.OnPointerDown(left);
            app.Focus("Sample");while(app.cameraDirector.IsMoving)yield return null;
            hold.OnPointerUp(right);
            check(app.ToolHeld&&hold.OwnerPointer==1,"Left-hand stirring continues through right-hand inspection and release");
            hold.OnPointerUp(left);
            check(!app.ToolHeld,"Releasing the owning pointer stops stirring");
        }
        if(app.IsBoiling)check(!app.flameVisual.gameObject.activeSelf,"Solvent bath uses an electric heater without an exposed flame: "+id);
        for(int i=0;i<5000&&!app.Simulation.HasRequiredObservations;i++)
        {
            var sim=app.Simulation;sim.Stir();sim.SetHeat(sim.bath<sim.settings.slowHeatingTemperature?sim.settings.warmingRate/sim.settings.maximumHeatingRate:sim.settings.gentleRate/sim.settings.maximumHeatingRate);sim.Tick(.1f);
            if(sim.onsetTime>=0&&!sim.onset.captured)app.Mark(true);
            if(!app.IsBoiling&&sim.endTime>=0&&!sim.completion.captured)app.Mark(false);
        }
        check(app.Simulation.HasRequiredObservations,"Required physical observation captured: "+id+" trial "+app.TrialNumber);
        app.Focus("Sample");while(app.cameraDirector.IsMoving)yield return null;snapshot(app,"Validation/"+id+"-Trial"+app.TrialNumber+".png");
        while(!app.At("shutdown"))yield return null;app.Action();while(!app.At("notebook"))yield return null;
    }
    static bool Moving(NaphthalenePracticalSession app){return app.items.Any(x=>x.item.IsGliding);}
    static void Place(NaphthalenePracticalSession app,string id,string destination,Action<bool,string> check)
    {
        app.workspace.TakeOut(id);var item=app.items.Single(b=>b.id==id).item;var zone=app.zones.Single(z=>z.name==destination);
        check(item.canDrag&&zone.canSnap,"Placement available: "+app.Definition.experimentId+" / "+id+" / "+destination);
        item.BeginDrag();item.transform.SetPositionAndRotation(zone.transform.position,zone.transform.rotation);check(zone.TrySnap(item),"Compatible destination accepts "+id);item.EndDrag(zone);
    }
}
