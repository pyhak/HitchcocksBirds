using HitchcocksBirds.Core;
using UnityEngine;
using UnityEngine.Scripting;

namespace HitchcocksBirds.Kada
{
    internal static class KadaCues
    {
        const int Hearing = 40;

        // Host only. The crack goes to the shooter alone, a body thud to players near the bird.
        internal static void Send(KadaCue cue, Vector3 pos, int shooter)
        {
            if (cue == KadaCue.None) return;
            var net = SingletonMonoBehaviour<ConnectionManager>.Instance;
            var me = GameManager.Instance.World.GetPrimaryPlayer();
            var package = NetPackageManager.GetPackage<NetPackageHbKada>().Setup(cue, pos);
            if (cue == KadaCue.PrivateCrack)
            {
                if (me != null && me.entityId == shooter) Play(cue, pos);
                else net.SendPackage(package, false, shooter);
                return;
            }
            Play(cue, pos);
            net.SendPackage(package, false, -1, -1, -1, pos, Hearing);
        }

        internal static void Play(KadaCue cue, Vector3 pos)
        {
            if (cue == KadaCue.PrivateCrack) KadaAudio.Crack();
            else if (cue == KadaCue.Bird) KadaAudio.Bird(pos);
        }
    }

    [Preserve]
    public class NetPackageHbKada : NetPackage
    {
        byte cue;
        Vector3 pos;

        public override NetPackageDirection PackageDirection { get { return NetPackageDirection.ToClient; } }

        internal NetPackageHbKada Setup(KadaCue c, Vector3 p) { cue = (byte)c; pos = p; return this; }

        public override void read(PooledBinaryReader _reader)
        {
            cue = _reader.ReadByte();
            pos = StreamUtils.ReadVector3(_reader);
        }

        public override void write(PooledBinaryWriter _writer)
        {
            base.write(_writer);
            _writer.Write(cue);
            StreamUtils.Write(_writer, pos);
        }

        public override void ProcessPackage(World _world, GameManager _callbacks)
        {
            if (_world != null) KadaCues.Play((KadaCue)cue, pos);
        }
    }
}
