using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace HitchcocksBirds.Kada
{
    // Isolated trials only (HB_KADA_TRIAL = path of a small text file, set by tools/trial.sh --kada-trial).
    //   aim=head|body   a fired stone starts towards that collider of the nearest bird; hit test, damage and roll stay real
    //   guest=on        a hit is written to and read from the vanilla damage package and processed twice, as if a guest had sent it
    //   guest=cheat     the same with 60000 damage
    //   drop=guest      all three slingshots, loaded, dropped through the vanilla drop package, as if a guest had sent it
    //   items=on        one log line per slingshot on the ground: renderers destroyed, drawing, hidden
    //   lift=x,y,z      first-person idle offset
    internal static class KadaTrial
    {
        static readonly string path = Environment.GetEnvironmentVariable("HB_KADA_TRIAL");
        static DateTime read;
        static float next;
        static string aim;
        internal static bool Guest;
        static bool cheat;

        internal static bool On { get { return !string.IsNullOrEmpty(path); } }

        internal static void Poll()
        {
            if (!On || Time.time < next) return;
            next = Time.time + .5f;
            try
            {
                if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) == read) return;
                read = File.GetLastWriteTimeUtc(path);
                aim = null;
                Guest = cheat = false;
                foreach (var line in File.ReadAllLines(path))
                {
                    var p = line.Split('=');
                    if (p[0] == "aim") aim = p[1] == "head" ? "E_BP_Head" : p[1] == "body" ? "E_BP_Body" : null;
                    if (p[0] == "guest") { cheat = p[1] == "cheat"; Guest = cheat || p[1] == "on"; }
                    if (p[0] == "drop") GuestDrop();
                    if (p[0] == "items") Items();
                    if (p[0] == "lift")
                    {
                        var v = p[1].Split(',');
                        KadaView.Lift = new Vector3(F(v[0]), F(v[1]), F(v[2]));
                    }
                }
                Log.Out("[HB.KADA] trial aim=" + aim + " guest=" + Guest + " lift=" + KadaView.Lift.ToString("0.00"));
            }
            catch (Exception e) { Log.Warning("[HB.KADA] trial " + e.Message); }
        }

        static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        static T Wire<T>(T package) where T : NetPackage, new()
        {
            var stream = new MemoryStream();
            var w = MemoryPools.poolBinaryWriter.AllocSync(false);
            w.SetBaseStream(stream);
            package.write(w);
            w.Flush();
            stream.Position = 0;
            var r = MemoryPools.poolBinaryReader.AllocSync(false);
            r.SetBaseStream(stream);
            int id = r.ReadUInt16();   // read by the package manager in a real session
            var copy = new T();
            copy.read(r);
            Log.Out("[HB.KADA] trial package " + typeof(T).Name + " id=" + id + " bytes=" + stream.Length + " left=" + (stream.Length - stream.Position));
            MemoryPools.poolBinaryWriter.FreeSync(w);
            MemoryPools.poolBinaryReader.FreeSync(r);
            return copy;
        }

        static void GuestDrop()
        {
            var world = GameManager.Instance.World;
            var me = world.GetPrimaryPlayer();
            float side = -.6f;
            foreach (var type in Core.KadaType.All)
            {
                var item = new ItemValue(ItemClass.GetItem(type.Item).type) { Meta = 1, SelectedAmmoTypeIndex = (byte)(type.Ammo.Length - 1) };
                var at = me.getHeadPosition() + me.GetForwardVector() * 1.5f + me.transform.right * side;
                side += .6f;
                Wire(new NetPackageItemDrop().Setup(new ItemStack(item, 1), at, Vector3.zero, Vector3.zero, 600, -1, false, 0)).ProcessPackage(world, GameManager.Instance);
            }
        }

        static void Items()
        {
            foreach (var e in GameManager.Instance.World.Entities.list)
            {
                var i = e as EntityItem;
                if (i == null || i.itemClass == null || Core.KadaType.Of(i.itemClass.Name) == null || i.meshRenderers == null) continue;
                int gone = 0, drawing = 0, hidden = 0;
                foreach (var r in i.meshRenderers)
                    if (r == null) gone++; else if (r.forceRenderingOff) hidden++; else if (r.enabled) drawing++;
                Log.Out("[HB.KADA] trial ground id=" + i.entityId + " kada=" + i.itemClass.Name + " loaded=" + i.itemStack.itemValue.Meta + " ammo=" + i.itemStack.itemValue.SelectedAmmoTypeIndex +
                    " destroyed=" + gone + " drawing=" + drawing + " hidden=" + hidden);
            }
        }

        internal static void GuestHit(World world, EntityAlive target, WorldRayHitInfo hit, ItemValue weapon, int strength)
        {
            int shooter = world.GetPrimaryPlayerId();
            var source = new DamageSourceEntity(EnumDamageSource.External, EnumDamageTypes.Piercing, shooter, hit.ray.direction, hit.transform.name, hit.hit.pos, Vector2.zero);
            source.AttackingItem = weapon;
            var response = new DamageResponse { Source = source, Strength = cheat ? 60000 : strength, Fatal = cheat, HitBodyPart = source.GetEntityDamageBodyPart(target), Random = .5f };
            var package = Wire(new NetPackageDamageEntity().Setup(target.entityId, response));
            Wire(new NetPackageHbKada().Setup(Core.KadaCue.Bird, hit.hit.pos));
            package.ProcessPackage(world, GameManager.Instance);
            package.ProcessPackage(world, GameManager.Instance);
        }

        internal static Vector3 Aim(Vector3 from, Vector3 velocity, float gravity)
        {
            if (!On || aim == null) return velocity;
            Collider best = null;
            float near = 40;
            foreach (var e in GameManager.Instance.World.Entities.list)
            {
                var v = e as EntityVulture;
                if (v == null || v.IsDead()) continue;
                foreach (var c in v.GetComponentsInChildren<Collider>())
                    if (c.CompareTag(aim) && Vector3.Distance(c.bounds.center + Origin.position, from) < near) { best = c; near = Vector3.Distance(c.bounds.center + Origin.position, from); }
            }
            if (best == null) { Log.Out("[HB.KADA] trial no target"); return velocity; }
            float speed = velocity.magnitude, t = near / speed;
            var at = best.bounds.center + Origin.position - Vector3.up * (.5f * gravity * t * t) + best.GetComponentInParent<EntityVulture>().GetVelocityPerSecond() * t;
            Log.Out("[HB.KADA] trial target=" + best.name + " at=" + (best.bounds.center + Origin.position).ToString("0.00") + " from=" + from.ToString("0.00") + " distance=" + near.ToString("0.0") + " size=" + best.bounds.size.ToString("0.00"));
            return (at - from).normalized * speed;
        }
    }
}
