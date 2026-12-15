using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public enum TileMoverState
{
    TileUnselected,
    TileSelected
}
public class playertilemover : MonoBehaviour
{
    public int TileSize = 5;
    selectabletile FocusedTile;
    TileMoverState State;

    public LayerMask CollisionCheckTargetLayer;
    BoxCollider TileMoverCollider;
    // Start is called before the first frame update
    void Start()
    {
        TileMoverCollider = GetComponent<BoxCollider>();
    }

    // Update is called once per frame
    void Update()
    {
        float HorizStep = 0.0f;
        float VertStep = 0.0f;

        if (Input.GetKeyUp("space") && FocusedTile != null)
        {

            if (State != TileMoverState.TileSelected)//not yet selected
            {
                FocusedTile.SelectTile();
                State = TileMoverState.TileSelected;
            }
            else //already selected
            {
                FocusedTile.PutTileBackDown();
                State = TileMoverState.TileUnselected;
            }
        }
        bool TileMoverMoveAttempted = false;

        if (Input.GetKeyDown("right") || Input.GetKeyDown("d"))
        {
            HorizStep = 1.0f;
            TileMoverMoveAttempted = true;
        }
        else if (Input.GetKeyDown("left") || Input.GetKeyDown("a"))
        {
            HorizStep = -1.0f;
            TileMoverMoveAttempted = true;
        }

        if (Input.GetKeyDown("up") || Input.GetKeyDown("w"))
        {
            VertStep = 1.0f;
            TileMoverMoveAttempted = true;
        }
        else if (Input.GetKeyDown("down") || Input.GetKeyDown("s"))
        {
            VertStep = -1.0f;
            TileMoverMoveAttempted = true;
        }


        if (TileMoverMoveAttempted)
        {
            bool AllowTileMove = false;
            Vector3 PotentialFuturePosition = transform.position + (new Vector3(HorizStep, 0, VertStep) * (float)(TileSize));
            selectabletile CollidingTile = CheckTileMoverOverlap(PotentialFuturePosition);

            if (State == TileMoverState.TileSelected)//tile currently selected and being moved
            {
                if (CollidingTile == null)
                {
                    AllowTileMove = true;
                }
            }
            else //no tile currently selected
            {
                AllowTileMove = true;

                //sets colliding tile as FocusedTile. FocusedTile becomes null if theres no colliding tile
                if (FocusedTile != null)
                {
                    FocusedTile.PutTileBackDown();
                }
                FocusedTile = CollidingTile;
                if (FocusedTile != null)
                {
                    FocusedTile.HoverTile();
                }
            }

            if (AllowTileMove)
            {
                transform.position = PotentialFuturePosition;
                if (State == TileMoverState.TileSelected)
                {
                    FocusedTile.transform.position = transform.position;
                }
            }
        }

        if (State == TileMoverState.TileSelected)
        {
            if (Input.GetKeyDown("q"))
            {
                FocusedTile.transform.Rotate(0, 90, 0);
            }
            if (Input.GetKeyDown("e"))
            {
                FocusedTile.transform.Rotate(0, -90, 0);
            }
        }
    }

    selectabletile CheckTileMoverOverlap(Vector3 PotentialFuturePosition)
    {
        Collider[] hitColliders = Physics.OverlapBox(PotentialFuturePosition, TileMoverCollider.bounds.extents, Quaternion.identity, CollisionCheckTargetLayer, QueryTriggerInteraction.Collide);

        selectabletile FoundTile = null;
        foreach (Collider col in hitColliders) 
        {
            FoundTile = col.GetComponent<selectabletile>();
            if (FoundTile != null)
            {
                break;
            }
        }

        if (!FoundTile)
        {
            return null;
        }

        if (FoundTile == FocusedTile)
        {
            return null;// (FoundTile == FocusedTile) can be true when the Focused tile is 2 tiles long - a Loopie Tile
        }
        else 
        {
            return FoundTile;
        }

    }


}
