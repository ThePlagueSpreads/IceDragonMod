using UnityEngine;

namespace IceDragon.MonoBehaviours;

public class BabyIceDragonTailUpdater : MonoBehaviour, IScheduledUpdateBehaviour
{
    public TrailManager manager;
    public float minSize = 0.1f;
    public float maxSize = 1f;
    public float minSnapSpeed = 10;
    public float maxSnapSpeed = 80;
    
    public int scheduledUpdateIndex { get; set; }

    public string GetProfileTag()
    {
        return "IceDragon.MonoBehaviours:BabyIceDragonTailUpdater";
    }

    public void ScheduledUpdate()
    {
        manager.segmentSnapSpeed = Mathf.Lerp(maxSnapSpeed, minSnapSpeed,
            Mathf.InverseLerp(minSize, maxSize, transform.localScale.x));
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