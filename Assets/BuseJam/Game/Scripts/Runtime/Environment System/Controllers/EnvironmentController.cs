using System.Collections;
using System.Collections.Generic;
using Game.Runtime.EnviromentSystem;
using UnityEngine;

public class EnvironmentController : MonoBehaviour
{
    [SerializeField] DockController dock;
    public DockController Dock => dock;
    [SerializeField] Transform busSpawnPos;
    [SerializeField] Transform busWaitPos;
    [SerializeField] Transform busCollectPos;
    [SerializeField] Transform busExitPos;

    public Vector3 BusSpawnPos => busSpawnPos.position;
    public Vector3 BusWaitPos => busWaitPos.position;
    public Vector3 BusCollectPos => busCollectPos.position;
    public Vector3 BusExitPos => busExitPos.position;
}
