// Wall Ready. Each client recreates poses from replicated eyes and local collision.
public sealed class WallReadySystem : GameObjectSystem
{
    public WallReadySystem( Scene scene ) : base( scene )
    {
        Listen( GameObjectSystem.Stage.StartUpdate, -100, UpdatePlayers, "Wall Ready" );
        Listen( GameObjectSystem.Stage.StartFixedUpdate, -100, GuardFire, "Wall Ready: fire" );
    }

    private WallReadyPose ownerPose;

    private void GuardFire()
    {
        if ( ownerPose.IsValid() && ownerPose.Blocked )
            Input.Clear( "attack1" );
    }

    private void UpdatePlayers()
    {
        if ( Scene.IsEditor || (!Networking.IsHost && !Scene.Camera.IsValid()) ) return;
        var local = Player.FindLocalPlayer();
        ownerPose = null;
        foreach ( var player in Scene.GetAllComponents<Player>() )
        {
            if ( !player.IsValid() || !player.Active ) continue;
            var pose = player.GetComponent<WallReadyPose>();
            if ( !pose.IsValid() ) pose = player.Components.Create<WallReadyPose>();
            pose.Sample( player );
            if ( player == local ) ownerPose = pose;
        }
        GuardFire();
    }
}

public sealed class WallReadyPose : Component, Component.IDamageable.IEvents
{
    private BaseCombatWeapon weapon;
    private BaseWeaponModel model;
    private Transform original, applied;
    private bool posed;
    public bool Blocked { get; private set; }
    public float Blend { get; private set; }
    private float reach;
    private Player holder;

    protected override void OnUpdate()
    {
        if ( posed && model.IsValid() && model.LocalTransform.Equals( applied ) )
            model.LocalTransform = original;
        posed = false;
        if ( Blend <= 0f || !holder.IsValid() || !holder.Controller.IsValid() ) return;
        var controller = holder.Controller;
        var body = controller.Renderer;
        if ( body.IsValid() )
        {
            var pitch = controller.EyeAngles.pitch;
            var raised = (pitch - 60f * Blend).Clamp( -85f, 85f );
            body.Animation.Parameters.TrySet( "aim_body_pitch", raised );
        }

    }

    private static float Reach( BaseCombatWeapon gun )
    {
        return gun.HoldType switch
        {
            "pistol_two_handed" => 27f,
            "pistol" when gun.PrimaryAmmoType.IsValid() => 25f,
            "smg" => 34f,
            "rifle" => 43f,
            "shotgun" => 41f,
            _ => 0f
        };
    }

    // The host checks its own collision and player state, never a client-supplied flag.
    public void OnDamaging( Component.IDamageable.DamageEvent hit )
    {
        if ( !Networking.IsHost || !holder.IsValid() || !holder.Controller.IsValid() ) return;
        var info = hit.DamageInfo;
        if ( info.IsExplosion || !info.Weapon.IsValid() ) return;
        var gun = info.Weapon.GetComponentInParent<BaseCombatWeapon>( true );
        if ( !gun.IsValid() || gun.GetComponentInParent<Player>( true ) != holder ) return;
        var length = Reach( gun );
        if ( length <= 0f ) return;
        var limit = ContactLimit( length, weapon == gun && Blocked );
        if ( WallDistance( holder, length ) > limit ) return;
        hit.AcceptedDamage = 0f;
        hit.Cancelled = true;
    }

    private static float ContactLimit( float length, bool blocked )
    {
        return 15f + (length - 15f) * 0.39f + (blocked ? 2f : 0f);
    }

    private float WallDistance( Player player, float length )
    {
        var eyes = player.Controller.EyeTransform;
        var trace = Scene.Trace.Ray( eyes.Position, eyes.Position + eyes.Rotation.Forward * length )
            .Radius( 2f ).IgnoreGameObjectHierarchy( player.GameObject )
            .WithoutTags( "trigger", "viewmodel", "player" ).Run();
        return trace.StartedSolid ? 0f : trace.Hit ? trace.Distance : length;
    }

    public void Sample( Player player )
    {
        holder = player;
        var inventory = player.GetComponent<PlayerInventory>();
        var next = inventory?.ActiveWeapon;
        if ( next != weapon )
        {
            Blend = 0f;
            Blocked = false;
            weapon = next;
        }
        reach = weapon.IsValid() ? Reach( weapon ) : 0f;
        if ( !player.Controller.IsValid() || reach <= 0f )
        {
            Blend = 0f;
            Blocked = false;
            return;
        }

        var distance = WallDistance( player, reach );
        Blocked = distance <= ContactLimit( reach, Blocked );
        var x = ((reach - distance) / (reach - 15f)).Clamp( 0f, 1f );
        var target = x * x * (3f - 2f * x);
        var speed = target > Blend ? 23f : 13f;
        Blend += (target - Blend) * (1f - System.MathF.Exp( -speed * Time.Delta ));
        if ( Blend < 0.001f ) { Blend = 0; return; }

    }

    protected override void OnPreRender()
    {
        if ( posed || Blend <= 0f || !weapon.IsValid() || !holder.IsValid() ) return;
        var controller = holder.Controller;
        if ( !controller.IsValid() ) return;
        if ( holder != Player.FindLocalPlayer() || controller.ThirdPerson ) return;
        var camera = Scene.Camera;
        if ( !camera.IsValid() || !weapon.ViewModel.IsValid() || !weapon.ViewModel.Active ) return;
        model = weapon.ViewModel.GetComponentInChildren<BaseWeaponModel>();
        if ( !model.IsValid() ) return;
        var eye = camera.WorldPosition;
        var forward = camera.WorldRotation.Forward;
        // Tip about a point in front of the eye so the receiver stays in frame.
        bool shortGun = reach < 30f;
        var pivot = eye + forward * (shortGun ? 13f : 10f) - camera.WorldRotation.Up * 5f;
        var turn = Rotation.FromAxis( camera.WorldRotation.Right, (shortGun ? 50f : 65f) * Blend );
        var shift = -forward * (shortGun ? 5f : 3f) * Blend + camera.WorldRotation.Right * (2f * Blend);
        original = model.LocalTransform;
        var pose = model.WorldTransform;
        pose.Position = pivot + turn * (pose.Position - pivot) + shift;
        pose.Rotation = turn * pose.Rotation;
        model.WorldTransform = pose;
        applied = model.LocalTransform;
        posed = true;
    }
}
