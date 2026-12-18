using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

public class trainscript : MonoBehaviour
{

    public Vector3 InitialJerk;
    public float InitialJerkDuration;
    public Vector3 InitialGravityAcceleration;


    motiontransformer CurrentRail = null;
    DebugLoadScene SceneManager;
    Vector3 CurrentJerk;
    Vector3 CurrentGravityAcceleration;
    Vector3 CurrentAcceleration;
    Vector3 CurrentVelocity;
    int TouchingRailsCount = 0;//how many rails is the train currently touching? //will be 2 at the most

    float TimeSinceCurrentJerkStarted = 0;
    float CurrentJerkDuration = 0;
    public float TrainHeightOverRail = 0;
    public float MaxAllowedCurveVelSquared = 25;
    BoxCollider TrainCollider;
    public LayerMask CollisionCheckTargetLayer;
    public float RestartAfterStuckWaitTime = 2.0f;
    bool TrainIsStuck = false;
    float TrainStuckTimer = 0.0f;
    bool InstaneousAccelerationThisFrame = false;
    Vector3 InstantaneousAcceleration;
    public GameObject ExplosionEffect;
    public float CrashWaitResetTime = 3.0f;
    float TimeSinceCrashed = 0.0f;
    bool IsCrashed = false;
    public GameObject TrainArtModel;

    // Start is called before the first frame update
    void Start()
    {
        CurrentGravityAcceleration = InitialGravityAcceleration;
        SetJerk(InitialJerk, InitialJerkDuration);
        CurrentVelocity = new Vector3(0, 0, 0);
        TrainCollider = GetComponent<BoxCollider>();
        SceneManager = FindAnyObjectByType<DebugLoadScene>();
    }

    public void IncrementTouchingRailCount()
    {
        TouchingRailsCount++;
    }

    public void DecrementTouchingRailCount()
    {
        TouchingRailsCount--;
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (IsCrashed)
        {
            TimeSinceCrashed += Time.fixedDeltaTime;
            if(TimeSinceCrashed >= CrashWaitResetTime) 
            {
                SceneManager.ReloadScene();
            }
            return;
        }
        if (ShouldTrainBeUnconstrained())
        {
            //UnityEngine.Debug.Log("train currently derailed");
            SetCurrentRail(null);
        }
        Vector3 NetAccleration = CurrentGravityAcceleration;
        if (TimeSinceCurrentJerkStarted < CurrentJerkDuration)
        {
            CurrentAcceleration += (CurrentJerk * (Time.fixedDeltaTime));
            TimeSinceCurrentJerkStarted += Time.fixedDeltaTime;
            NetAccleration += CurrentAcceleration; //abit of trickery here: we're only accelerating if we're also jerking. this way we're not stuck with constant acceleration.
        }
        else
        {
            CurrentAcceleration = Vector3.zero;//reset this
        }

        CurrentVelocity += NetAccleration * (Time.fixedDeltaTime);
        if (InstaneousAccelerationThisFrame)
        {
            Vector3 newvelocity = CurrentVelocity + InstantaneousAcceleration;
            if (Vector3.Dot(newvelocity, CurrentVelocity) < 0)//this checks if the instanteous velocity reverses the train direction
            {
                //just dont let the train reverse lmao
                newvelocity = Vector3.zero;
            }
            CurrentVelocity = newvelocity;
            InstaneousAccelerationThisFrame = false;
        }

        if (CurrentRail)//constain velocity onto rail direction
        {
            switch (CurrentRail.ThisTileType)
            {
                case TileType.Linear:
                    float VelocityInConstraintDir = Vector3.Dot(CurrentRail.GetConstraintForwardDirection(), CurrentVelocity);
                    CurrentVelocity = VelocityInConstraintDir * CurrentRail.GetConstraintForwardDirection();
                    break;

                case TileType.Radial:
                    Vector3 UnitVecCircleCenterToTrain = Vector3.Normalize(transform.position - CurrentRail.GetCircleCenter());
                    float VelocityInRadiusDir = Vector3.Dot(UnitVecCircleCenterToTrain, CurrentVelocity);
                    CurrentVelocity -= (VelocityInRadiusDir * UnitVecCircleCenterToTrain);
                    float VelocityInNormalDir = Vector3.Dot(CurrentRail.GetConstraintNormalDirection(), CurrentVelocity);
                    CurrentVelocity -= (VelocityInNormalDir * CurrentRail.GetConstraintNormalDirection());
                    break;
            }


        }


        transform.position += CurrentVelocity * (Time.fixedDeltaTime);

        if (CurrentRail)//constrain position onto rail
        {
            switch (CurrentRail.ThisTileType)
            {
                case TileType.Linear:
                    //we have to do a "closest point on the ray to the object" calculation here. the "ray" is the rail, and the object is the train.
                    //we're then going to move the train to that point found on the ray
                    Vector3 RayPoint = CurrentRail.gameObject.transform.position;//the point can be on point on the ray, and the ray here is the rail
                    Vector3 RayDirectionUnitVec = CurrentRail.GetConstraintForwardDirection();
                    Vector3 RayPointToObject = transform.position - RayPoint;
                    float RayPointToObject_ProjectedOntoRay = Vector3.Dot(RayPointToObject, RayDirectionUnitVec);
                    transform.position = RayPoint + (RayPointToObject_ProjectedOntoRay * RayDirectionUnitVec);//set train to closest point on ray
                    break;

                case TileType.Radial:
                    Vector3 SphereCenterToTrain = Vector3.Normalize(transform.position - CurrentRail.GetCircleCenter());
                    Vector3 Flattened_SphereCenterToTrain = Vector3.ProjectOnPlane(SphereCenterToTrain, CurrentRail.GetConstraintNormalDirection());
                    transform.position = CurrentRail.GetCircleCenter() + (CurrentRail.GetCircleRadius() * Vector3.Normalize(Flattened_SphereCenterToTrain));
                    break;


                case TileType.Loopie:

                    Vector3 LoopieStartPointToObject = transform.position - CurrentRail.GetLoopieStartingPoint() ;
                    float TrainDistanceHorizDir = Vector3.Dot(LoopieStartPointToObject, CurrentRail.GetLoopieHorizDir());
                    TrainDistanceHorizDir = Mathf.Max(0.0f, TrainDistanceHorizDir);
                    float t = TrainDistanceHorizDir / CurrentRail.GetLoopieHorizLen();
                    Vector3 RadialOffset = UnityEngine.Quaternion.AngleAxis(t * 360.0f, CurrentRail.GetLoopieHorizDir()) * CurrentRail.GetLoopieRadiusWorldVecDown();
                    Vector3 ForwardOffset = TrainDistanceHorizDir * CurrentRail.GetLoopieHorizDir();
                    transform.position = CurrentRail.GetLoopieStartingPoint() + RadialOffset + ForwardOffset;
                    break;
            }


            //now that the train is on the rail, give it the height offset:
            transform.position += CurrentRail.GetConstraintNormalDirection() * TrainHeightOverRail;

            UnityEngine.Debug.Log("Train velocity is " + CurrentVelocity.magnitude);
            //  UnityEngine.Debug.Log("time.fixedDeltaTime is " + Time.fixedDeltaTime);
        }


        float almost_zero = 1E-3f;// 1 * 10 ^ -3
        if (CurrentRail && CurrentVelocity.sqrMagnitude <= almost_zero)
        {
            if (!TrainIsStuck)
            {
                TrainIsStuck = true;
                TrainStuckTimer = 0.0f;
            }
            transform.forward = CurrentRail.GetConstraintForwardDirection();
        }
        else
        {
            TrainIsStuck = false;
            transform.forward = Vector3.Normalize(CurrentVelocity);
        }

        if (TrainIsStuck)
        {
            TrainStuckTimer += Time.fixedDeltaTime;
            if (TrainStuckTimer >= RestartAfterStuckWaitTime)
            {
                SceneManager.ReloadScene();
            }
        }

    }

    bool ShouldTrainBeUnconstrained()
    {
        /*Collider[] hitColliders = Physics.OverlapBox(TrainCollider.bounds.center, TrainCollider.bounds.extents, Quaternion.identity, CollisionCheckTargetLayer, QueryTriggerInteraction.Collide);

        foreach (Collider col in hitColliders)
        {
            if (col.GetComponent<motiontransformer>()!= null)
            {
                return false;//a rail is touching this train
            }
        }*/
        if (TouchingRailsCount == 0)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    void SetJerk(Vector3 val, float duration)
    {
        TimeSinceCurrentJerkStarted = 0.0f;
        CurrentJerk = val;
        CurrentJerkDuration = duration;
    }

    public void SingleFrameAcclerateByVal(Vector3 val)
    {
        InstaneousAccelerationThisFrame = true;
        InstantaneousAcceleration = val;
    }
    public Vector3 GetCurrentVelocity()
    {
        return CurrentVelocity;
    }

    public void SetCurrentRail(motiontransformer rail)
    {
        CurrentRail = rail;
    }

    public bool IsTrainOnThisRail(motiontransformer rail)
    {
        return CurrentRail == rail;
    }

    public void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "CrashesTrain")
        {
            TrainArtModel.SetActive(false);
            GameObject Explosion = Instantiate(ExplosionEffect);
            Explosion.transform.parent = null;
            Explosion.transform.position = transform.position;
            IsCrashed = true;
        }
    }
}
