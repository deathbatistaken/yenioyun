# GardenArcade Quality Pass Verification Report
Date: 2026-11-25 23:33:19

- [PASS] [Sec1] Animator Farm StateMachine: UpperLayer=True, States(Idle/FarmStart/FarmLoop/FarmEnd)=True, NoAnyStateSpam=True
- [PASS] [Sec1] UpperBodyMask Spine Isolation: BodyActive=False
- [PASS] [Sec1] Player & Camera Singletons: StateMachine=True, RootMotion=False, ActiveCams=1, Listeners=1
- [PASS] [Sec1] Camera SmoothDamp Delta Continuity: MaxStepPerFrame=0,0000m
- [PASS] [Sec2] UpgradeStation Visual-Only: NoWorldInteractable=True, NoOnTriggerEnter=True
- [PASS] [Sec2] Single Entry & Touch Area: Controller=True, StartsClosed=True, HudBtnSize=(256.00, 92.00)
- [PASS] [Sec2] UpgradeScreenController Open/Close: Opened=True, Closed=True
- [PASS] [Sec3] 50-Level Economy Simulation & Asserts: AllAssertionsPassed=True
- [PASS] [Sec4] Customer Matrix (Customer_Female): AnimatorCount=1, Enabled=1, ValidHuman=True, Controller=True, NonTPoseArm=True
- [PASS] [Sec4] Customer Matrix (Customer_Male): AnimatorCount=1, Enabled=1, ValidHuman=True, Controller=True, NonTPoseArm=True
- [PASS] [Sec4] Customer Matrix (Customer_Peasant): AnimatorCount=1, Enabled=1, ValidHuman=True, Controller=True, NonTPoseArm=True
- [PASS] [Sec4] Matrix Coverage: 24/24 variant-state pairs passed
- [PASS] [Sec5] Quest Economy, Idempotency & Clamp: CheapestUpgrade=$250, QuestReward=$250, NoDoubleCount=True, ClampedAndCompleted=True
- [PASS] [Sec6] Pool, Fog, Ambient VFX & Wind Shader: ItemPool=True, Fog=True, ParticleSystems=3, WindShader=True, Instancing=True

## Summary: PASS=14, FAIL=0
