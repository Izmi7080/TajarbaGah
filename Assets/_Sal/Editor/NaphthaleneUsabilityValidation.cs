// INTEGRATION (Tajarbagah): ported from the stand-alone project. Opens the practical scene directly (the shared
// menu replaces the old launcher), returns through MainMenu_Azm, and writes reports to Logs/SalValidation (not committed).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class NaphthaleneUsabilityValidation
{
    const string Active="NP.UsabilityValidation";
    const string BenchOnly="NP.BenchOnly";
    static IEnumerator routine;
    static double start;
    static bool previousBackground;
    static readonly List<string> report=new List<string>();
    static NaphthaleneUsabilityValidation()
    {
        EditorApplication.update+=Update;
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Active,false))return;
            previousBackground=Application.runInBackground;
            Application.runInBackground=true;
            routine=SessionState.GetBool("NP.CloseupOnly",false)?Closeups():Run(SessionState.GetBool(BenchOnly,false));start=EditorApplication.timeSinceStartup;
        };
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Isolate(){if(SessionState.GetBool(Active,false))PracticalProgressStore.OverrideDirectory=Path.GetFullPath("Logs/SalValidation/UsabilityTestSaves");}
    [MenuItem("Naphthalene/Validate full experience")]
    public static void Start()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before validating.");
        Directory.CreateDirectory("Logs/SalValidation");SessionState.SetBool(Active,true);report.Clear();
        EditorSceneManager.OpenScene("Assets/_Sal/Scenes/Melting_Point_Naphthalene.unity");EditorApplication.EnterPlaymode();
    }
    public static void CheckCloseups(){SessionState.SetBool("NP.CloseupOnly",true);Start();}
    [MenuItem("Naphthalene/Validate bench and tap")]
    public static void CheckBench()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before validating.");
        SessionState.SetBool(BenchOnly,true);Start();
    }
    static IEnumerator Closeups()
    {
        yield return null;yield return null;
        var app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();
        foreach(var id in PracticalDefinitions.AssignedIds)
        {
            if(app.Definition.experimentId!=id){app.Menu();app.SelectExperiment(id);yield return null;yield return null;app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();while(app==null||app.ui.CanvasRoot==null){yield return null;app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();}}
            app.Begin(PracticalMode.Guided);app.ui.CloseStudy();app.RetryHeating();
            var settle=Settle(app);while(settle.MoveNext())yield return settle.Current;
            app.Focus("Sample");while(app.cameraDirector.IsMoving)yield return null;yield return null;
            var marker=app.Beaker.Find("Target water filling line").GetComponent<LineRenderer>();
            Check(!marker.enabled,"Sample close-up is clear of the enlarged beaker calibration mark: "+id);
            if(app.IsBoiling){Check(app.items.Single(b=>b.id=="fusion").item.gameObject.activeInHierarchy,"Prepared fusion tube is visible in boiling inspection: "+id);Shot(app,id+"-ClearFusion");}
            app.Focus("Thermometer");while(app.cameraDirector.IsMoving)yield return null;yield return null;
            Check(!marker.enabled,"Thermometer close-up is clear of the beaker calibration mark: "+id);
            app.Focus("Immersion");while(app.cameraDirector.IsMoving)yield return null;yield return null;
            Check(marker.enabled,"Immersion still shows the marked water level: "+id);
            if(app.IsBoiling){app.ui.ShowStudy(false);Shot(app,id+"-StudySetup");app.ui.CloseStudy();}
        }
    }
    static void Update()
    {
        if(routine==null)return;
        EditorApplication.QueuePlayerLoopUpdate();
        try{if(EditorApplication.timeSinceStartup-start>600)throw new Exception("Usability workflow timeout.");if(!routine.MoveNext())End();}
        catch(Exception e){report.Add("FAIL: "+e);Debug.LogException(e);End();}
    }
    static void Check(bool value,string text){if(!value)throw new Exception(text);report.Add("PASS: "+text);File.WriteAllLines("Logs/SalValidation/UsabilityProgress.txt",report);}
    static IEnumerator Settle(NaphthalenePracticalSession app)
    {
        int idleFrames=0;
        while(idleFrames<3)
        {
            yield return null;
            idleFrames=app.Busy||app.cameraDirector.IsMoving||app.items.Any(b=>b.item.IsGliding)?0:idleFrames+1;
        }
    }
    static void Place(NaphthalenePracticalSession app,string id,string name)
    {
        var item=app.items.Single(b=>b.id==id).item;var zone=app.zones.Single(z=>z.name==name);
        Check(item.gameObject.activeInHierarchy&&item.canDrag,"Offered real object is available: "+id);
        item.BeginDrag();item.transform.SetPositionAndRotation(zone.transform.position,zone.transform.rotation);
        Check(zone.TrySnap(item),"Placement works in current view: "+name);item.EndDrag(zone);
    }
    static IEnumerator Run(bool benchOnly)
    {
        yield return null;yield return null;
        if(Application.isBatchMode)Time.captureDeltaTime=.02f;
        var app=UnityEngine.Object.FindFirstObjectByType<NaphthalenePracticalSession>();
        Check(app!=null,"Practical scene opens");
        app.ui.ShowStudy(false);Check(app.ui.PageVisible&&app.InMenu,"Study can be opened before starting");
        app.ui.SelectStudy(1);yield return null;
        var study=app.ui.CanvasRoot.GetComponentsInChildren<ScrollRect>().Single();
        var initial=study.content.anchoredPosition.y;
        var wheel=new PointerEventData(EventSystem.current){scrollDelta=new Vector2(0,-12)};
        study.OnScroll(wheel);yield return null;
        Check(study.content.anchoredPosition.y>initial&&study.verticalScrollbar.gameObject.activeInHierarchy,"Study scrolls by wheel and shows a scroll thumb");
        var swipe=new PointerEventData(EventSystem.current){pointerId=17,button=PointerEventData.InputButton.Left,position=new Vector2(500,300)};
        study.OnBeginDrag(swipe);swipe.position+=Vector2.up*10000;study.OnDrag(swipe);study.OnEndDrag(swipe);
        yield return null;
        Check(study.verticalNormalizedPosition<.01f&&study.content.GetComponent<Text>().text.Contains("12."),"Study swipe reaches the final procedure step");
        app.ui.CloseStudy();
        app.Begin(PracticalMode.Guided);yield return null;
        Check(app.DocumentOpen&&app.ui.PageVisible&&Time.timeScale==0,"Guided start automatically opens a paused orientation");
        Shot(app,"UsabilityStudy");app.ui.CloseStudy();yield return null;
        Check(!app.DocumentOpen&&Time.timeScale==1,"Start at bench closes orientation and resumes");
        Check(!app.ui.CanvasRoot.GetComponentsInChildren<PracticalTraySlot>(true).Any(),"No inventory tray or tray handlers remain in the HUD");
        Check(!app.workspace.IsStored("tripod")&&app.workspace.IsStored("gauze")&&app.workspace.IsStored("pestle"),"Only currently offered apparatus starts on the table");
        CheckBenchUI(app,"Assembly");
        Shot(app,"UsabilityBench");
        Place(app,"tripod","PlaceTripod");var wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(!app.workspace.IsStored("gauze"),"Gauze appears on the table after tripod placement");
        Place(app,"gauze","PlaceGauze");wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"beaker","PlaceBeaker");while(!app.At("water"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.cameraDirector.CurrentAnchorName=="Bath bench"&&InFrame(app,app.Beaker.position),"Water begins at a close shot of the bath bench");
        Shot(app,"ChemistryBenchCarry");
        var beaker=app.items.Single(b=>b.id=="beaker").item;
        var cam=app.cameraDirector.cam;
        RenderTexture testPixels=null;
        if(cam.pixelWidth<160){testPixels=new RenderTexture(1600,900,24);cam.targetTexture=testPixels;}
        Vector2 pickup=app.cameraDirector.cam.WorldToScreenPoint(beaker.transform.position+Vector3.up*.05f);
        Physics.SyncTransforms();
        app.drag.WorldPointerDown(pickup);
        var beforeCarry=cam.transform.position;
        app.InspectCurrentAction();
        Check(!app.cameraDirector.IsMoving&&cam.transform.position==beforeCarry,"Camera waits while a finger is down on the beaker");
        app.drag.WorldPointerUp(pickup);
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.BeakerAtSinkStation&&app.cameraDirector.CurrentAnchorName=="Sink placement","Tapping the beaker carries it and the camera to the sink");
        Check(InFrame(app,app.Beaker.position+Vector3.up*.04f)&&InFrame(app,app.sinkDestination.transform.position+Vector3.up*.04f),"The short sink placement drag fits the close view");
        Shot(app,"ChemistrySinkPlacement");
        pickup=cam.WorldToScreenPoint(beaker.transform.position+Vector3.up*.05f);
        Vector2 drop=cam.WorldToScreenPoint(app.sinkDestination.transform.position+Vector3.up*.04f);
        Check(app.drag.BeginHandle(beaker,pickup,211),"A simulated touch can own the beaker during transfer");
        app.drag.EndHandle(drop,999);
        Check(app.drag.IsHolding,"A different finger cannot release the beaker");
        for(int i=0;i<25;i++)
        {
            app.drag.MoveHandle(Vector2.Lerp(pickup,drop,Mathf.Min(1,(i+1)/12f)),211);
            yield return null;
        }
        var releasePosition=beaker.transform.position;
        app.drag.EndHandle(drop,211);
        if(testPixels!=null){cam.targetTexture=null;UnityEngine.Object.Destroy(testPixels);}
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.waterFill.atSink,$"Dragging to the main sink snaps the beaker under the outlet (visual position on release {releasePosition:F3})");
        var mark=app.Beaker.Find("Target water filling line");
        Vector3 point=cam.WorldToViewportPoint(mark.position);
        Check(app.cameraDirector.CurrentAnchorName=="Tap"&&point.z>0&&point.x>.1f&&point.x<.9f&&point.y>.1f&&point.y<.9f,
            $"Dropping the beaker automatically frames the fill line and original tap ({app.cameraDirector.CurrentAnchorName}, {point:F2})");
        Check(InFrame(app,app.WaterControlPoint)&&InFrame(app,mark.position),"Both the handle and the fill line fit the close-up");
        Check(Mathf.Abs(cam.transform.position.y-mark.position.y)<.002f&&Mathf.Abs(cam.transform.forward.y)<.01f,
            "The filling camera looks horizontally at the height of the 100 mL line");
        CheckBenchUI(app,"Water filling");
        float aspect=cam.aspect;
        cam.aspect=20f/9;
        app.InspectCurrentAction();wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(InFrame(app,app.WaterControlPoint)&&InFrame(app,mark.position),
            "The handle and eye-level fill line stay framed at a 20:9 phone aspect ratio");
        cam.aspect=aspect;
        app.InspectCurrentAction();wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.Beaker.Find("Target water filling line")!=null,"Target level is marked on the actual beaker");
        Check(!app.ui.CanvasRoot.GetComponentsInChildren<Transform>().Any(t=>t.name=="Water volume"),"Filling uses the physical line without a separate numeric card");
        Check(app.tapRoot.name=="tap"&&app.transform.Find("Tap station")==null,"The water controls use the original lab tap without a duplicate station");
        Check(Vector2.Distance(new Vector2(app.tapSpout.position.x,app.tapSpout.position.z),new Vector2(app.sinkDestination.transform.position.x,app.sinkDestination.transform.position.z))<.01f,"Tap outlet aligns with the receiving beaker");
        var tapCamera=cam.transform.position;
        TapWorld(app,app.WaterControlPoint);for(int i=0;i<5;i++)yield return null;TapWorld(app,app.WaterControlPoint);
        Check(app.waterFill.volumeMl>0&&!app.waterFill.tapOn,"Tap starts and stops from inspection");
        Check(cam.transform.position==tapCamera&&!app.cameraDirector.IsMoving,"Starting and stopping water does not move the camera");
        app.waterFill.volumeMl=app.WaterSettings.targetMl+app.WaterSettings.toleranceMl+10;
        yield return null;
        Check(!app.CanCarryWaterBeaker,"An overfilled beaker cannot advance in Guided");
        Button empty=null;for(int i=0;i<30&&empty==null;i++){empty=app.ui.CanvasRoot.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Empty");if(empty==null)yield return null;}
        if(empty==null)throw new Exception("Empty button did not appear within 30 frames of overfilling");
        empty.onClick.Invoke();
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.waterFill.volumeMl==0,"Empty lets students recover from overfilling");
        TapWorld(app,app.WaterControlPoint);if(!app.waterFill.tapOn)throw new Exception("Tap did not reopen");
        while(app.waterFill.volumeMl<100)yield return null;
        TapWorld(app,app.WaterControlPoint);app.waterFill.volumeMl=100;yield return null;Shot(app,"ChemistryTapFill");
        Check(Mathf.Abs(app.waterVisual.TransformPoint(Vector3.up).y-app.Beaker.Find("Target water filling line").position.y)<.002f,"Water surface and target line agree at 100 mL");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.ui.CanvasRoot.GetComponentInChildren<PracticalViewJoystick>()==null,"The view joystick stays out of the water interaction");
        TapWorld(app,app.Beaker.position+Vector3.up*.06f);
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.BeakerBackAtBench&&app.cameraDirector.CurrentAnchorName=="Bath bench","Tapping the filled beaker returns it to a close bath view");
        pickup=cam.WorldToScreenPoint(app.Beaker.position+Vector3.up*.045f);
        drop=cam.WorldToScreenPoint(app.zones.Single(z=>z.name=="PlaceBeaker").transform.position+Vector3.up*.04f);
        Check(app.drag.BeginHandle(beaker,pickup,212),"A new touch can pick up the filled beaker after returning");
        app.drag.MoveHandle(drop,212);app.drag.EndHandle(drop,212);
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.preparation.water,"The filled beaker snaps back onto the gauze");
        while(!app.At("seal"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        var refill=app.ui.CanvasRoot.GetComponentsInChildren<Button>(true).Single(b=>b.name=="Refill water");
        Check(!refill.gameObject.activeInHierarchy,"The bench hides the refill action until the beaker is selected");
        app.Focus("Immersion");wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        TapWorld(app,app.Beaker.position+Vector3.up*.06f);
        // The context buttons are placed in the UI's Update, which can run before or after this check in a frame.
        for(int frame=0;frame<10&&!(refill.isActiveAndEnabled&&refill.interactable);frame++)yield return null;
        Check(refill.isActiveAndEnabled&&refill.interactable,"Tapping the beaker reveals its refill action");
        refill.onClick.Invoke();Check(app.At("water")&&app.preparation.waterReturnStep=="seal"&&app.preparation.tripod&&app.preparation.gauze,"Refill returns to water without discarding assembly");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"beaker","FillAtSink");wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        app.RefillWater();wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.waterFill.volumeMl==0,"Refill empties the beaker at the sink");
        app.waterFill.volumeMl=100;app.ToggleTap();app.ToggleTap();wait=Settle(app);while(wait.MoveNext())yield return wait.Current;Place(app,"beaker","PlaceBeaker");while(!app.At("seal"))yield return null;
        Check(string.IsNullOrEmpty(app.preparation.waterReturnStep)&&app.preparation.water,"Refilling resumes the interrupted preparation task");
        var packing=CheckPacking(app);while(packing.MoveNext())yield return packing.Current;
        var clamp=CheckThermometerPlacement(app);while(clamp.MoveNext())yield return clamp.Current;
        Check(InFrame(app,app.Beaker.position+Vector3.up*.05f),"Immersion keeps the beaker in view");
        CheckBenchUI(app,"Clamp and immerse","Move thermometer");
        app.ui.CanvasRoot.GetComponentsInChildren<Button>().Single(b=>b.name=="Why?").onClick.Invoke();
        yield return null;
        CheckBenchUI(app,"Clamp and immerse with Why expanded","Move thermometer");
        Shot(app,"ChemistryClearImmersion");
        yield return null;
        var depthHandle=app.ui.CanvasRoot.GetComponentsInChildren<PracticalDragHandle>().Single(h=>h.name=="Move thermometer");
        var depthPointer=new PointerEventData(EventSystem.current){pointerId=16,position=RectTransformUtility.WorldToScreenPoint(null,depthHandle.transform.position)};
        var thermometerRoot=app.thermometer.position;
        float pixelsPerMetre=Vector2.Distance(cam.WorldToScreenPoint(thermometerRoot),cam.WorldToScreenPoint(thermometerRoot+Vector3.up));
        depthHandle.OnPointerDown(depthPointer);
        depthPointer.position+=Vector2.up*((app.immersedRootY-thermometerRoot.y)*pixelsPerMetre);
        depthHandle.OnDrag(depthPointer);
        depthHandle.OnPointerUp(depthPointer);
        Check(app.DepthValid,"Dragging the same handle down sets a valid immersion depth on release");
        Vector3 clampOnShaft=app.thermometer.InverseTransformPoint(app.ThermometerClampPoint);
        Check(clampOnShaft.y>.27f&&clampOnShaft.y<.317f&&new Vector2(clampOnShaft.x,clampOnShaft.z).magnitude<.01f,
            "The clamp jaws stay around the upper shaft at immersion depth");
        app.ui.CanvasRoot.GetComponentsInChildren<Button>().Single(b=>b.name=="Confirm").onClick.Invoke();
        while(!app.At("ignite"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        app.Action();
        while(!app.At("heat"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"stirrer","PlaceStirrer");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        app.Focus("Thermometer");wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        var heatButton=app.ui.CanvasRoot.GetComponentsInChildren<Button>().Single(b=>b.name=="Heat");
        heatButton.onClick.Invoke();yield return null;
        // Feedback round 2: in Guided the heating lesson shows its reason inline, so Why? only appears in other states.
        app.ui.CanvasRoot.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Why?")?.onClick.Invoke();yield return null;
        Check(app.ui.CanvasRoot.GetComponentsInChildren<RectTransform>().Any(r=>r.name=="Notice"),"Heating status is visible for the overlap check");
        CheckBenchUI(app,"Heating with thermometer, heat slider and Why expanded");
        Shot(app,"ChemistryClearThermometer");
        yield return null;
        var melting=CheckMeltingViews(app);while(melting.MoveNext())yield return melting.Current;
        app.Begin(PracticalMode.Assessment);yield return null;app.steps.GoTo("heat");app.Mark(true);app.Mark(false);app.ui.ShowReadings();yield return null;
        Check(app.DocumentOpen&&app.ui.PageVisible,"Readings sheet pauses the experiment");
        Check(app.ui.CanvasRoot.GetComponentsInChildren<Text>(true).Count(t=>t.text=="Trial 1"||t.text=="Trial 2")>=2,"Readings are displayed in side-by-side trial columns");
        Check(app.Simulation.onset.captured&&app.Simulation.completion.captured,"Captured temperatures remain available while viewing readings");
        var calculator=app.ui.CanvasRoot.GetComponentInChildren<Tajurbah_Gah.calc>();Check(calculator!=null,"Physics project's calculator is instantiated beside readings");
        calculator.resetCalc();foreach(var digit in new[]{"8","0",".","2"})calculator.digitClick(digit);calculator.opClick("+");foreach(var digit in new[]{"8","0",".","4"})calculator.digitClick(digit);calculator.opClick("=");calculator.opClick("/");calculator.digitClick("2");calculator.opClick("=");
        float result;Check(float.TryParse(calculator.GetOutputValue(),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out result)&&Mathf.Abs(result-80.3f)<.001f,"Borrowed calculator evaluates the two-trial mean");
        var mean=app.ui.CanvasRoot.GetComponentsInChildren<InputField>(true).Single(f=>f.name=="Mean");app.ui.SelectCalculatorTarget(mean);app.ui.CanvasRoot.GetComponentsInChildren<Button>().Single(b=>b.name=="btnAssign").onClick.Invoke();
        Check(app.Draft.calculatedMean==calculator.GetOutputValue(),"Assign transfers calculator output to the chosen saved field");Shot(app,"ChemistryReadingsPaper");app.ui.CloseReadings();
        app.ui.OpenPage("Workbook");yield return null;Shot(app,"ChemistryWorkbookPaper");app.ui.ClosePage();
        app.ui.ShowStudy(false);app.ui.SelectStudy(4);Check(!app.ui.CanvasRoot.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("Worked examples")),"Assessment study does not expose worked answers");app.ui.CloseStudy();
        if(benchOnly)yield break;
        AllPracticalValidation.Models(Check);
        var all=AllPracticalValidation.Run(Check,(a,path)=>Shot(a,Path.GetFileNameWithoutExtension(path)),true);while(all.MoveNext())yield return all.Current;
    }
    static IEnumerator CheckThermometerPlacement(NaphthalenePracticalSession app)
    {
        var wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"capillary","AttachCapillary");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.cameraDirector.CurrentAnchorName=="Attachment"&&InFrame(app,app.rubberBand.position)&&InFrame(app,app.bandAttachedTarget.position),
            "The attachment close-up shows the loose thread and the place it will tie");
        CheckBenchUI(app,"Thread attachment");
        Shot(app,"ChemistryThreadAttachment");
        yield return null;
        TapWorld(app,app.rubberBand.position);
        Check(app.Busy,"Tapping the loose thread starts the tying animation");
        while(!app.At("immerse"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.preparation.band&&app.rubberBand.parent==app.thermometer,"Tied thread stays attached when moving the assembly");
        var thermometer=app.items.Single(b=>b.id=="thermometer").item;
        var handle=app.ui.CanvasRoot.GetComponentsInChildren<PracticalDragHandle>().Single(h=>h.item==thermometer);
        var camera=app.cameraDirector.cam;
        Check(InFrame(app,app.ThermometerGripPoint)&&InFrame(app,app.ThermometerClampPoint),
            "Placement frames both the thermometer grip and the real clamp");
        Canvas.ForceUpdateCanvases();
        Vector2 grip=camera.WorldToScreenPoint(app.ThermometerGripPoint);
        Vector2 clamp=camera.WorldToScreenPoint(app.ThermometerClampPoint);
        Vector2 start=RectTransformUtility.WorldToScreenPoint(null,handle.transform.position);
        Check(Vector2.Distance(start,grip)<camera.pixelHeight*.08f,"Move handle sits next to the glass shaft");
        Shot(app,"ChemistryClampPlacement");
        yield return null;

        Physics.SyncTransforms();
        app.drag.WorldPointerDown(grip);
        app.drag.WorldPointerMove(grip+Vector2.right*24f);
        Check(app.drag.HeldItem==thermometer,"The glass shaft can be grabbed directly");
        app.drag.WorldPointerUp(clamp-Vector2.up*(camera.pixelHeight*.20f));
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(!app.preparation.clamped,"Dropping onto the bath instead of the clamp returns the thermometer");

        var touch=new PointerEventData(EventSystem.current){pointerId=15,position=start,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(touch,hits);
        Check(hits.Count>0&&hits[0].gameObject==handle.gameObject,"The on-apparatus Move handle receives the touch");
        handle.OnPointerDown(touch);
        Check(app.drag.HeldItem==thermometer,"The Move handle grips the assembly");
        touch.position=Vector2.Lerp(start,clamp,.5f);
        handle.OnDrag(touch);yield return null;
        touch.position=clamp;
        handle.OnDrag(touch);
        handle.OnPointerUp(touch);
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.preparation.clamped&&thermometer.CurrentZone?.name=="ClampThermometer"&&camera==app.cameraDirector.cam,
            "Releasing at the real clamp snaps the thermometer upright and keeps the full-screen camera");
        Check(app.cameraDirector.CurrentAnchorName=="Immersion"&&!app.DepthValid,"Clamping opens the depth view with the bulb above the water");
        CheckBenchUI(app,"Clamped thermometer",handle.gameObject.name);
    }
    static IEnumerator CheckMeltingViews(NaphthalenePracticalSession app)
    {
        var sim=app.Simulation;
        Check(Mathf.Approximately(sim.ActiveClockScale,8f),"Naphthalene warms up at the original clock speed");
        var rail=app.ui.CanvasRoot.GetComponentsInChildren<RectTransform>().Single(r=>r.name=="ObservationControls");
        var buttons=rail.GetComponentsInChildren<Button>();
        Check(rail.GetComponentsInChildren<Text>().All(t=>!t.text.Contains("°C")),
            "Melting controls have no duplicate digital temperature");
        buttons.Single(b=>b.name=="Sample").onClick.Invoke();
        var wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        for(int i=0;i<5000&&sim.onsetTime<0;i++)
        {
            sim.Stir();
            sim.SetHeat((sim.bath<sim.settings.slowHeatingTemperature?sim.settings.warmingRate:sim.settings.gentleRate)/sim.settings.maximumHeatingRate);
            sim.Tick(.05f);
        }
        Check(sim.onsetTime>=0&&Mathf.Approximately(sim.ActiveClockScale,3f),"Naphthalene is at its slower clock speed when first liquid appears");
        buttons.Single(b=>b.name=="First liquid").onClick.Invoke();
        Check(sim.onset.captured&&sim.IsTimely(sim.onset)&&!app.Message.Contains("°C"),
            "Marking first liquid saves the reading without showing a temperature in the HUD");
        float marked=sim.onset.temperature;
        buttons.Single(b=>b.name=="Thermometer").onClick.Invoke();
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Vector3 meniscus=app.thermometer.TransformPoint(new Vector3(0,.065f+.22f*sim.thermometer/100f,-.006f));
        Check(app.cameraDirector.CurrentAnchorName=="Thermometer"&&InFrame(app,meniscus)&&sim.endTime<0,
            "Thermometer close-up frames the live meniscus while the sample is still melting");
        CheckBenchUI(app,"Reading the thermometer at first liquid");
        Shot(app,"ChemistryMeltingThermometer");
        yield return null;
        buttons.Single(b=>b.name=="Sample").onClick.Invoke();
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.cameraDirector.CurrentAnchorName=="Sample"&&sim.endTime<0&&sim.onset.temperature==marked,
            "The student can return to the sample before it fully melts and the first reading stays saved");
        Check(app.CurrentInstruction.Contains("Mark Fully liquid"),"Returning to the sample advances the prompt to the next observation");
        for(int i=0;i<500&&sim.endTime<0;i++){sim.Stir();sim.Tick(.05f);}
        float interval=sim.endTime-sim.onsetTime;
        Check(interval>=19f&&interval<=22f,$"Gentle heating gives about 20 seconds to observe both stages ({interval:F1} s)");
        buttons.Single(b=>b.name=="Fully liquid").onClick.Invoke();
        Check(sim.HasRequiredObservations&&sim.IsTimely(sim.completion),"Both temperatures can be saved after switching views");
    }
    static IEnumerator CheckPacking(NaphthalenePracticalSession app)
    {
        var wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"capillary","SealCapillary");while(!app.At("sample"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"sample","LoadSample");while(!app.At("grind"))yield return null;
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Place(app,"pestle","PlacePestle");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        app.SetToolHeld(true);while(app.preparation.grind<app.GrindingTarget)yield return null;
        app.SetToolHeld(false);while(!app.At("pack"))yield return null;
        app.InspectCurrentAction();
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        var buttons=app.ui.CanvasRoot.GetComponentsInChildren<Button>(true);
        var options=buttons.Single(b=>b.name=="Options");
        var alternateSettle=buttons.Single(b=>b.name=="Settle powder");
        var empty=buttons.Single(b=>b.name=="Empty tube");
        var move=buttons.Single(b=>b.name=="Move capillary");
        Check(options.isActiveAndEnabled&&!alternateSettle.isActiveAndEnabled&&!empty.isActiveAndEnabled&&!move.isActiveAndEnabled,
            "Packing starts with a single Options control and a direct drag prompt");
        var tube=app.items.Single(b=>b.id=="capillary").item;
        var spot=app.zones.Single(z=>z.name=="CollectPowder");
        var cam=app.cameraDirector.cam;
        var tubeCenter=tube.transform.TransformPoint(Vector3.up*.022f);
        Check(InFrame(app,tubeCenter)&&InFrame(app,app.mortarCentre.position),"The tube and mortar fit the packing close-up");
        CheckBenchUI(app,"Capillary collection");
        Shot(app,"ChemistryCapillaryCollect");
        yield return null;

        Vector2 center=cam.WorldToScreenPoint(tubeCenter);
        Vector2 root=cam.WorldToScreenPoint(tube.transform.position);
        var side=Vector2.Perpendicular((center-root).normalized);
        Vector2 pickup=center+side*Mathf.Max(12,cam.pixelHeight*.019f);
        Vector2 drop=(Vector2)cam.WorldToScreenPoint(spot.transform.position)+pickup-root;
        Physics.SyncTransforms();
        app.drag.WorldPointerDown(pickup);
        app.drag.WorldPointerMove(Vector2.Lerp(pickup,drop,.4f));
        Check(app.drag.HeldItem==tube,"An off-center touch beside the thin tube picks up the apparatus");
        app.drag.WorldPointerMove(drop);
        app.drag.WorldPointerUp(drop);
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        float loose=app.preparation.VisibleColumnMm;
        Check(app.preparation.sampleHeightMm==app.SampleSettings.collectionIncrementMm&&app.preparation.packedHeightMm==0&&!tube.canDrag,
            "Dragging into the mortar collects loose powder before enabling another dip");
        Check(app.CurrentInstruction.StartsWith("Tap the highlighted tube"),"The instruction switches to settling after a dip");
        CheckBenchUI(app,"Capillary settling");
        Shot(app,"ChemistryCapillaryPack");
        yield return null;

        TapWorld(app,tube.transform.TransformPoint(Vector3.up*.022f));
        Check(app.Busy,"Tapping the tube starts the settling animation");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.preparation.PackingFraction==1&&app.preparation.VisibleColumnMm<loose&&tube.canDrag,
            "Settling compacts the visible column and unlocks the next dip");
        Check(app.CurrentInstruction.StartsWith("Drag the tube"),"The instruction returns to collecting after settling");

        Place(app,"capillary","CollectPowder");
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        options.onClick.Invoke();yield return null;
        Check(alternateSettle.isActiveAndEnabled&&empty.isActiveAndEnabled,"Options reveals the available recovery controls");
        CheckBenchUI(app,"Capillary options open");
        alternateSettle.onClick.Invoke();
        wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        Check(app.preparation.PackingFraction==1&&!alternateSettle.isActiveAndEnabled,"The fallback settles powder and closes Options");
        options.onClick.Invoke();yield return null;
        Check(move.isActiveAndEnabled,"Options offers a drag handle when collection is available");
        empty.onClick.Invoke();yield return null;
        Check(!app.preparation.collected&&app.preparation.packedHeightMm==0&&tube.canDrag&&!empty.isActiveAndEnabled,
            "Empty tube resets the height and restores the collection prompt");

        while(app.At("pack")&&!app.preparation.sampleAccepted)
        {
            Place(app,"capillary","CollectPowder");
            wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
            TapWorld(app,tube.transform.TransformPoint(Vector3.up*.022f));
            wait=Settle(app);while(wait.MoveNext())yield return wait.Current;
        }
        while(!app.At("attach"))yield return null;
        Check(app.SampleSettings.Accepts(app.preparation.sampleHeightMm,app.preparation.packedHeightMm),
            "Reaching the packed target advances Guided to attaching the sample");
    }
    static bool InFrame(NaphthalenePracticalSession app,Vector3 world)
    {
        var point=app.cameraDirector.cam.WorldToViewportPoint(world);
        return point.z>0&&point.x>.08f&&point.x<.92f&&point.y>.12f&&point.y<.82f;
    }
    static void TapWorld(NaphthalenePracticalSession app, Vector3 world)
    {
        Vector2 point=app.cameraDirector.cam.WorldToScreenPoint(world);
        Physics.SyncTransforms();
        app.drag.WorldPointerDown(point);
        app.drag.WorldPointerUp(point);
    }
    static void CheckBenchUI(NaphthalenePracticalSession app, string shot, string inSceneControl=null)
    {
        Canvas.ForceUpdateCanvases();
        // HCI 2026-12: the lab fills the full width and everything below the top bar (the bar never covers apparatus).
        var labView=app.cameraDirector.cam.rect;
        var topBar=app.ui.CanvasRoot.GetComponentsInChildren<RectTransform>().FirstOrDefault(r=>r.name=="Top bar");
        float barBottom=1;
        if(topBar!=null){var barCorners=new Vector3[4];topBar.GetWorldCorners(barCorners);barBottom=barCorners[0].y/Screen.height;}
        Check(labView.x==0&&labView.y==0&&labView.width==1&&Mathf.Abs(labView.height-barBottom)<.01f,shot+" renders the lab across the full display below the top bar");
        var safe=Screen.safeArea;
        // HCI 2026-12 (step 4): the coach line sits along the bottom edge, so the work area starts above it.
        // Circle labels and the 2-second stage intro are meant to appear over the bench.
        var corners=new Vector3[4];
        float workBottom=safe.yMin+1;
        var coach=app.ui.CanvasRoot.GetComponentsInChildren<RectTransform>().FirstOrDefault(r=>r.name=="Current task"&&r.gameObject.activeInHierarchy);
        if(coach!=null){coach.GetWorldCorners(corners);if(corners[1].y<safe.yMin+safe.height*.2f)workBottom=corners[1].y+1;}
        var view=Rect.MinMaxRect(safe.xMin+safe.width*PracticalUIController.BenchLeft+1,workBottom,
            safe.xMin+safe.width*PracticalUIController.BenchRight-1,safe.yMin+safe.height*PracticalUIController.BenchTop-1);
        var overlaps=new List<string>();
        var moveControl=inSceneControl==null?null:app.ui.CanvasRoot.GetComponentsInChildren<PracticalDragHandle>().Single(h=>h.name==inSceneControl).transform;
        foreach(var graphic in app.ui.CanvasRoot.GetComponentsInChildren<Graphic>())
        {
            if(!graphic.isActiveAndEnabled||graphic.color.a==0||graphic.GetComponentInParent<CanvasGroup>() is CanvasGroup group&&group.alpha==0
                ||moveControl!=null&&(graphic.transform==moveControl||graphic.transform.IsChildOf(moveControl))
                ||graphic.name.StartsWith("Guide ring ")||graphic.name=="Drag direction"
                ||graphic.GetComponentInParent<RectTransform>()!=null&&(graphic.transform.IsChildOf(app.ui.CanvasRoot)&&(InNamed(graphic.transform,"Stage intro")||InNamed(graphic.transform,"Touch label")||InNamed(graphic.transform,"Target label")))||graphic is Text text&&string.IsNullOrEmpty(text.text))continue;
            graphic.rectTransform.GetWorldCorners(corners);
            var bounds=Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
            if(bounds.Overlaps(view))overlaps.Add(graphic.name);
        }
        Check(overlaps.Count==0,shot+" keeps panels and controls outside the central work area"+
            (overlaps.Count>0?" (overlap: "+string.Join(", ",overlaps)+")":""));
    }
    static bool InNamed(Transform item,string name){for(var t=item;t!=null;t=t.parent)if(t.name==name)return true;return false;}
    static void Shot(NaphthalenePracticalSession app,string name)
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
        Snapshot(app,"Logs/SalValidation/"+name+".png");
    }
    // Copied from NaphthaleneValidation.Snapshot (that tool rewrites the scene layout, so it is not imported).
    static void Snapshot(NaphthalenePracticalSession app,string path)
    {
        app.ui.Refresh();Canvas.ForceUpdateCanvases();
        var canvas=app.ui.CanvasRoot.GetComponent<Canvas>();var camera=app.cameraDirector.cam;
        if(!app.InMenu&&!app.DocumentOpen&&!app.ShowingResults&&!Application.isBatchMode)
        {
            ScreenCapture.CaptureScreenshot(path);
            return;
        }
        var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float oldPlane=canvas.planeDistance;
        var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;float oldAspect=camera.aspect;
        var target=new RenderTexture(1600,900,24);
        File.WriteAllText(path+".txt","Camera: "+camera.transform.position+" rotation "+camera.transform.eulerAngles+" fov "+camera.fieldOfView+" mask "+camera.cullingMask+" near "+camera.nearClipPlane+"\n"+
            string.Join("\n",app.items.Select(b=>b.id+": "+b.item.transform.position+" active="+b.item.gameObject.activeInHierarchy+" renderers="+string.Join(",",b.item.GetComponentsInChildren<Renderer>(true).Select(r=>r.name+":"+r.enabled+":"+r.gameObject.activeInHierarchy)))));
        try
        {
            camera.targetTexture=target;camera.aspect=1600f/900f;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=Mathf.Max(.006f,camera.nearClipPlane*1.2f);
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;
            var texture=new Texture2D(1600,900,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,1600,900),0,0);texture.Apply();
            File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.Destroy(texture);
            if(path.Contains("Heating"))
            {
                canvas.enabled=false;camera.Render();RenderTexture.active=target;
                var world=new Texture2D(1600,900,TextureFormat.RGB24,false);world.ReadPixels(new Rect(0,0,1600,900),0,0);world.Apply();File.WriteAllBytes(path+".world.png",world.EncodeToPNG());UnityEngine.Object.Destroy(world);canvas.enabled=true;
            }
        }
        finally
        {
            canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=oldPlane;
            camera.targetTexture=oldTarget;camera.aspect=oldAspect;RenderTexture.active=oldActive;
            UnityEngine.Object.Destroy(target);Canvas.ForceUpdateCanvases();
        }
    }
    static void End()
    {
        Time.captureDeltaTime=0;
        Application.runInBackground=previousBackground;
        string reportPath=SessionState.GetBool(BenchOnly,false)?"Logs/SalValidation/ChemistryBenchValidation.txt":
            SessionState.GetBool("NP.CloseupOnly",false)?"Logs/SalValidation/CloseupValidation.txt":"Logs/SalValidation/UsabilityValidation.txt";
        routine=null;File.WriteAllLines(reportPath,report);SessionState.SetBool(BenchOnly,false);SessionState.SetBool("NP.CloseupOnly",false);SessionState.SetBool(Active,false);EditorApplication.ExitPlaymode();
        if(Application.isBatchMode)EditorApplication.Exit(report.Any(x=>x.StartsWith("FAIL:"))?1:0);
    }
}
