using ECCLibrary.Mono;
using UnityEngine;

namespace IceDragon.MonoBehaviours;

public class BabyIceDragonDontRoarInAcu : MonoBehaviour, IScheduledUpdateBehaviour
{
    public CreatureVoice voice;
    public WaterParkCreature creature;
    
    public int scheduledUpdateIndex { get; set; }

    public string GetProfileTag()
    {
        return "IceDragon.MonoBehaviours:BabyIceDragonDontRoarInACU";
    }

    public void ScheduledUpdate()
    {
        voice.enabled = !creature.IsInsideWaterPark();
    }

    private void OnEnable()
    {
        UpdateSchedulerUtils.Register(this);
    }

    private void OnDisable()
    {
        UpdateSchedulerUtils.Deregister(this);
    }
}