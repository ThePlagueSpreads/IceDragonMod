using System.Collections;
using System.Collections.Generic;
using ECCLibrary;
using ECCLibrary.Data;
using ECCLibrary.Mono;
using IceDragon.MaterialModifiers;
using IceDragon.MonoBehaviours;
using Nautilus.Assets;
using Nautilus.Extensions;
using Nautilus.Handlers;
using Nautilus.Utility;
using Nautilus.Utility.MaterialModifiers;
using UnityEngine;

namespace IceDragon.Registration.Prefabs;

public class IceDragonPrefab(PrefabInfo info, bool baby) : CreatureAsset(info)
{
    private float SwimVelocity => baby ? 4f : 16f;
    private float ChaseVelocity => baby ? 6f : 22f;
    private float MaxVelocity => baby ? 1.4f : 18f;
    
    private const float SwimPriority = 0.3f;
    private const float AvoidTerrainPriority = 0.7f;
    private const float AvoidObstaclesPriority = 0.69f;
    private const float StayAtLeashPriority = 0.74f;
    private const float FleePriority = 0.35f;
    private const float AttackLastTargetPriority = 0.75f;
    private const float AttackCyclopsPriority = 0.83f;
    private const float RangedAttackPriority = 0.9f;

    protected override CreatureTemplate CreateTemplate()
    {
        var template = new CreatureTemplate(() =>
                ModRegistration.Assets.LoadAsset<GameObject>(baby ? "IceDragonBaby" : "IceDragonPrefab"),
            BehaviourType.Leviathan, EcoTargetType.Leviathan, 8_000)
        {
            SwimRandomData = new SwimRandomData(SwimPriority, SwimVelocity, new Vector3(33, 2, 33), 3.5f, 1f, true),
            SwimBehaviourData = new SwimBehaviourData(0.3f),
            LocomotionData = new LocomotionData(12, 0.15f, 1, 0f, true),
            Mass = baby ? 550 : 1500,
            AvoidTerrainData = baby ? null : new AvoidTerrainData(AvoidTerrainPriority, SwimVelocity, 30, 30),
            AvoidObstaclesData = new AvoidObstaclesData(AvoidObstaclesPriority, SwimVelocity,
                avoidTerrainOnly: !baby, baby ? 3 : 10, baby ? 3 : 10),
            AnimateByVelocityData = new AnimateByVelocityData(MaxVelocity, 30, 3, false, 3),
            StayAtLeashData = new StayAtLeashData(StayAtLeashPriority, SwimVelocity, baby ? 25 : 90),
            FleeOnDamageData = new FleeOnDamageData(FleePriority, SwimVelocity, 400f),
            EyeFOV = -0.9f,
            BioReactorCharge = 1000,
            CellLevel = baby ? LargeWorldEntity.CellLevel.Medium : LargeWorldEntity.CellLevel.Far,
            RespawnData = new RespawnData(false),
            CanBeInfected = false,
            BehaviourLODData = new BehaviourLODData(1000, 2000, 5000),
            AggressiveToPilotingVehicleData = baby ? null : new AggressiveToPilotingVehicleData(40, 0.3f),
            AttackCyclopsData = baby ? null : new AttackCyclopsData(AttackCyclopsPriority, ChaseVelocity, 140, 0.4f, 4, 0.01f, 0.6f),
            AggressiveWhenSeeTargetList = new List<AggressiveWhenSeeTargetData>
            {
                new(EcoTargetType.Leviathan, 0.5f, 100, 2)
            }
        };

        if (baby)
        {
            template.SetWaterParkCreatureData(
                new WaterParkCreatureDataStruct(0.1f, 0.3f, 0.8f, 4,
                    false, true, new CustomGameObjectReference(IceDragonEgg.ClassId)));
        }
        
        return template;
    }

    protected override IEnumerator ModifyPrefab(GameObject prefab, CreatureComponents components)
    {
        // Trail manager
        var tailRoot = prefab.transform.SearchChild("Tail");
        var tailTrailManager = new TrailManagerBuilder(components, tailRoot, baby ? 10 : 6);
        tailTrailManager.SetTrailArrayToChildrenWithCondition(t => t.name.ToLowerInvariant().StartsWith("tail"));
        var trailManager = tailTrailManager.Apply();
        if (baby) prefab.AddComponent<BabyIceDragonTailUpdater>().manager = trailManager;
        
        // Modify physics
        components.Rigidbody.angularDrag = 0.1f;
        components.WorldForces.underwaterDrag = 0.1f;

        // Immunity to cold damage
        var modifier = prefab.AddComponent<DamageModifier>();
        modifier.damageType = DamageType.Cold;
        modifier.multiplier = 0f;
        
        if (Plugin.RedPlagueInstalled)
        {
            var infectedMixin = prefab.AddComponent<InfectedMixin>();
            infectedMixin.renderers = prefab.GetComponentsInChildren<Renderer>(true);
        }

        var head = prefab.transform.SearchChild("Head").gameObject;
        
        // SOUNDS
        var emitter = head.AddComponent<FMOD_CustomEmitter>();
        emitter.followParent = true;
        var roarSound = baby ? ModAudio.BabyRoar : ModAudio.Roar;
        emitter.SetAsset(roarSound);
        
        var voice = prefab.AddComponent<CreatureVoice>();
        voice.emitter = emitter;
        voice.closeIdleSound = roarSound;
        voice.animator = components.Animator;
        voice.animatorTriggerParam = "roar";
        if (baby)
        {
            voice.minInterval = 45;
            voice.maxInterval = 65;
        }
        else
        {
            voice.minInterval = 20;
            voice.maxInterval = 30;
        }
        voice.playSoundOnStart = true;
        voice.farThreshold = 50f;

        // Fix baby being loud AF in the ACU / water park
        if (baby && prefab.TryGetComponent<WaterParkCreature>(out var wpc))
        {
            var dontRoarInAcu = prefab.AddComponent<BabyIceDragonDontRoarInAcu>();
            dontRoarInAcu.creature = wpc;
            dontRoarInAcu.voice = voice;
            voice.playSoundOnStart = false;
        }
        
        // Flinch sound
        if (baby)
            prefab.AddComponent<SoundOnDamage>().sound = ModAudio.BabyFlinch;
        
        // AGGRESSION
        AggressiveWhenSeeTarget aggression = baby
            ? prefab.AddComponent<BabyIceDragonAggression>()
            : prefab.AddComponent<AggressiveWhenSeePlayer>();
        aggression.targetType = EcoTargetType.Shark;
        aggression.maxRangeMultiplier = MaxRangeMultiplierCurve;
        aggression.distanceAggressionMultiplier = DistanceAggressionMultiplierCurve;
        aggression.lastTarget = components.LastTarget;
        aggression.creature = components.Creature;
        aggression.aggressionPerSecond = 1.6f;
        aggression.maxRangeScalar = 150;
        aggression.maxSearchRings = 3;
        aggression.ignoreSameKind = true;
        aggression.targetShouldBeInfected = false;
        aggression.minimumVelocity = 0;
        aggression.hungerThreshold = 0;
        
        if (aggression is AggressiveWhenSeePlayer aggressionToPlayer)
            aggressionToPlayer.playerAttackInterval = 10f;
        
        // ATTACKING BEHAVIOR
        var attackLastTarget = prefab.AddComponent<IceDragonAttack>();
        attackLastTarget.isBaby = baby;
        attackLastTarget.evaluatePriority = AttackLastTargetPriority;
        attackLastTarget.swimVelocity = ChaseVelocity;
        attackLastTarget.aggressionThreshold = 0.6f;
        attackLastTarget.minAttackDuration = 10;
        attackLastTarget.maxAttackDuration = 17;
        attackLastTarget.pauseInterval = 13;
        attackLastTarget.rememberTargetTime = 15;
        attackLastTarget.resetAggressionOnTime = true;
        attackLastTarget.lastTarget = components.LastTarget;
        attackLastTarget.voice = voice;
        attackLastTarget.minActionCheckInterval = 2;

        // GRAB ATTACK
        IceDragonGrab grab = null;
        if (!baby) // only the adult can grab vehicles
        {
            grab = prefab.AddComponent<IceDragonGrab>();
            grab.creature = components.Creature;
            var vehicleAttachPoint = prefab.transform.SearchChild("VehicleAttachPoint");
            grab.seamothAttachPoint = vehicleAttachPoint;
            var grabSound = vehicleAttachPoint.gameObject.AddComponent<FMOD_CustomEmitter>();
            grabSound.followParent = true;
            grabSound.playOnAwake = false;
            grabSound.SetAsset(ModAudio.VehicleAttack);
            grab.grabSound = grabSound;

            var seaglideTask = CraftData.GetPrefabForTechTypeAsync(TechType.Seaglide);
            yield return seaglideTask;
            var seaglide = seaglideTask.GetResult();
            var particlePrefab = seaglide.transform.Find("xSeaGlideTrail/WaterTrail_smk").gameObject;
            var particleObj = Object.Instantiate(particlePrefab, prefab.transform.SearchChild("ColdParticleSource"));
            particleObj.transform.localPosition = Vector3.zero;
            particleObj.transform.localScale = Vector3.one * 0.8f;
            var coldParticles = particleObj.GetComponent<ParticleSystem>();
            var coldParticlesMain = coldParticles.main;
            coldParticlesMain.playOnAwake = false;
            coldParticlesMain.scalingMode = ParticleSystemScalingMode.Local;
            coldParticlesMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            coldParticlesMain.maxParticles = 60;
            grab.coldEffect = coldParticles;
        }

        // MELEE ATTACK
        var meleeTrigger = prefab.transform.SearchChild("AttackTrigger");
        var lowerMeleeTrigger = prefab.transform.SearchChild("LowerAttackTrigger");

        if (baby) // BABY MELEE ATTACK
        {
            var meleeAttack = prefab.AddComponent<MeleeAttack>();
            meleeAttack.creature = components.Creature;
            meleeAttack.animator = components.Animator;
            meleeAttack.lastTarget = components.LastTarget;
            meleeAttack.liveMixin = components.LiveMixin;
            meleeAttack.mouth = meleeAttack.gameObject;
            meleeAttack.canBiteVehicle = false;
            meleeAttack.canBitePlayer = false;
            meleeAttack.canBiteCyclops = false;
            meleeAttack.biteInterval = 2;
            meleeAttack.biteDamage = 100;
            
            // set up bite trigger
            CreaturePrefabUtils.AddOnTouchTrigger(meleeTrigger.gameObject, prefab,
                nameof(MeleeAttack), "OnTouch");
            
            var biteSound = head.AddComponent<FMOD_StudioEventEmitter>();
            biteSound.minInterval = 1.2f;
            biteSound.asset = ModAudio.BabyBite;
            biteSound.path = ModAudio.BabyBite.path;
            meleeAttack.attackSound = biteSound;
        }
        else // ADULT MELEE ATTACK
        {
            var meleeAttack = prefab.AddComponent<IceDragonMeleeAttack>();
            meleeAttack.grab = grab;
            meleeAttack.creature = components.Creature;
            meleeAttack.animator = components.Animator;
            meleeAttack.lastTarget = components.LastTarget;
            meleeAttack.liveMixin = components.LiveMixin;
            meleeAttack.mouth = meleeAttack.gameObject;
            meleeAttack.lowerTrigger = lowerMeleeTrigger.gameObject;
        
            var biteSound = head.AddComponent<FMOD_CustomEmitter>();
            biteSound.followParent = true;
            biteSound.playOnAwake = false;
            biteSound.SetAsset(ModAudio.Bite);
            meleeAttack.biteSoundEmitter = biteSound;
            
            // Kill cinematic
            var killCinematic = prefab.AddComponent<PlayerCinematicController>();
            killCinematic.animatedTransform = prefab.transform.SearchChild("PlayerAttachTransform");
            killCinematic.animator = components.Animator;
            killCinematic.animParam = string.Empty;
            killCinematic.playerViewAnimationName = "reaper_attack";
            killCinematic.interpolationTime = 0.25f;
            killCinematic.interpolationTimeOut = 0.25f;
            killCinematic.animParamReceivers = [];
            killCinematic.interpolateAnimParam = string.Empty;
            meleeAttack.cinematicController = killCinematic;
            
            // upper trigger
            meleeTrigger.gameObject.AddComponent<IceDragonMeleeTrigger>().melee = meleeAttack;
            
            // lower trigger
            var lower = lowerMeleeTrigger.gameObject.AddComponent<IceDragonMeleeTrigger>();
            lower.melee = meleeAttack;
            lower.lower = true;
        }

        prefab.AddComponent<VFXSchoolFishRepulsor>();
        components.SkyApplier.dynamic = true;
        
        var iceProjectileSource = prefab.transform.SearchChild("IceProjectileSpawn");
        
        // Ranged attack
        var ranged = prefab.AddComponent<IceDragonRangedAttack>();
        ranged.evaluatePriority = RangedAttackPriority;
        ranged.swimVelocity = SwimVelocity;
        ranged.swimInterval = 0.5f;
        ranged.aggressionThreshold = 0.5f;
        ranged.minAttackDuration = 4f;
        ranged.maxAttackDuration = 7f;
        ranged.pauseInterval = 14;
        ranged.rememberTargetTime = 8;
        ranged.lastTarget = components.LastTarget;
        ranged.minDistanceToTarget = baby ? 5 : 12;
        ranged.maxCastingDistance = baby ? 50 : 100;
        ranged.lookDirectionTransform = iceProjectileSource;
        ranged.grab = grab;
        ranged.attackTypes =
        [
            new RangedAttackLastTarget.RangedAttackType
            {
                ammoPrefab = null,
                ammoVelocity = 0,
                animChargeParameter = null,
                animParameter = null,
                attackChance = 1,
                attackSound = null,
                castDelay = 1,
                chargeTime = 1,
                castProjectileInterval = 15,
                maxProjectiles = 1,
                projectilesSpread = 0
            }
        ];
        ranged.creature = components.Creature;
        ranged.projectile  = ModRegistration.Assets.LoadAsset<GameObject>("IceDragonProjectile"); 
        ranged.ammoSpawnPoint = iceProjectileSource;
        ranged.bodyColliders = prefab.GetComponentsInChildren<Collider>(true);
        ranged.minActionCheckInterval = 3;
        ranged.isBaby = baby;
        
        yield return null;
    }
    
    protected override void PostRegister()
    {
        if (baby)
        {
            return;
        }
        
        PDAScanner.EntryData entryData = new PDAScanner.EntryData
        {
            key = TechType,
            encyclopedia = "IceDragon",
            scanTime = 8,
            isFragment = false,
            destroyAfterScan = false
        };
        PDAHandler.AddCustomScannerEntry(entryData);

        PDAHandler.AddEncyclopediaEntry(
            key: "IceDragon",
            path: "Lifeforms/Fauna/Leviathans",
            title: null,
            desc: null,
            image: ModRegistration.Assets.LoadAsset<Texture2D>("IceDragonEncyFramed"),
            popupImage: ModRegistration.Assets.LoadAsset<Sprite>("IceDragonPopup")
        );
    }

    protected override void ApplyMaterials(GameObject prefab)
    {
        MaterialUtils.ApplySNShaders(prefab, 5.2f, baby ? 1.5f : 5, 1f,
            new IceDragonMaterialModifier(baby),
            new IgnoreParticleSystemsModifier());
    }
    
    private static readonly AnimationCurve MaxRangeMultiplierCurve = new(new Keyframe[3]
    {
        new Keyframe(0.0f, 1f, 0.0f, 0.0f, 0.333f, 0.333f),
        new Keyframe(0.5f, 0.5f, 0.0f, 0.0f, 0.333f, 0.333f),
        new Keyframe(1f, 1f, 0.0f, 0.0f, 0.333f, 0.333f)
    });
    
    private static readonly AnimationCurve DistanceAggressionMultiplierCurve = new(new Keyframe[2]
    {
        new Keyframe(0.0f, 1f, 0.0f, 0.0f, 0.333f, 0.333f),
        new Keyframe(1f, 0.0f, -3f, -3f, 0.333f, 0.333f)
    });
}
