using UnityEngine;
using UnityEngine.Tilemaps;
using FleuffStudios.Sandbox;
using Project.Architecture;

public class PlayerClimbState : PlayerState
{
    private float _previousGravity = 1.75f;

    public PlayerClimbState(PlayerController player, StateMachine stateMachine, string animBoolName)
        : base(player, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();

        if (player.RB == null)
            return;

        _previousGravity = player.RB.gravityScale;
        player.RB.gravityScale = 0f;
        player.RB.linearVelocity = Vector2.zero;
        player.SetClimbPassage(true);
        player.SnapToClimbable();
    }

    public override void Exit()
    {
        player.ReleaseClimb();
        player.SetClimbPassage(false);

        if (player.RB != null)
            player.RB.gravityScale = _previousGravity;

        base.Exit();
    }

    public override void LogicUpdate()
    {
        base.LogicUpdate();

        if (player.JumpInput)
        {
            stateMachine.ChangeState(player.JumpState);
            return;
        }

        if (TryStepOffTop())
        {
            stateMachine.ChangeState(player.StateForCurrentMove());
            return;
        }

        if (!player.IsOnClimbable())
            stateMachine.ChangeState(player.IsGrounded() ? player.StateForCurrentMove() : player.JumpState);
    }

    public override void PhysicsUpdate()
    {
        if (player.RB == null)
            return;

        float speed = player.BaseSpeed * 0.5f;
        float vertical = player.InputY * speed;
        if (vertical < 0f && SolidGroundBelow())
            vertical = 0f;

        player.RB.linearVelocity = new Vector2(0f, vertical);
        if (!LeavingAtLedge())
            player.SnapToClimbable();
    }

    private bool LeavingAtLedge()
    {
        if (Mathf.Abs(player.InputX) < 0.5f)
            return false;

        int direction = player.InputX > 0f ? 1 : -1;
        return player.TryFindLedge(direction, out _, out _);
    }

    private bool TryStepOffTop()
    {
        if (Mathf.Abs(player.InputX) < 0.5f || player.RB == null)
            return false;

        int direction = player.InputX > 0f ? 1 : -1;
        if (!player.TryFindLedge(direction, out float standX, out float surfaceY))
            return false;

        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null)
            return false;

        float dx = standX - body.bounds.center.x;
        float dy = surfaceY + 0.1f - body.bounds.min.y;
        player.RB.position += new Vector2(dx, dy);
        player.RB.linearVelocity = new Vector2(direction * 3f, 0f);
        return true;
    }

    private bool SolidGroundBelow()
    {
        Collider2D body = player.GetComponent<Collider2D>();
        if (body == null)
            return false;

        Vector2 origin = new Vector2(body.bounds.center.x, body.bounds.min.y + 0.02f);
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 0.12f);
        if (hit.collider == null || hit.collider == body)
            return false;

        Tilemap map = hit.collider.GetComponent<Tilemap>();
        if (map == null)
            map = hit.collider.GetComponentInParent<Tilemap>();

        if (map == null)
            return true;

        Vector3Int cell = map.WorldToCell(hit.point - hit.normal * 0.04f);
        return !FleuffSandbox.IsClimbable(map, cell);
    }
}
