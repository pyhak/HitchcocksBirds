using System;

namespace HitchcocksBirds.Core
{
    // Lazily resolved entity class id. 7 Days To Die class ids are name hashes and can be negative
    // (animalZombieVulture is -1520029843 in V3.5.0 b16), so the id itself never encodes the state.
    internal sealed class ClassRef
    {
        internal enum State { Unresolved, Valid, Missing }

        readonly string name;
        internal State Status { get; private set; }
        internal int Id { get; private set; }

        internal ClassRef(string name) { this.name = name; }

        internal string Name { get { return name; } }

        // ready: the class list is loaded; lookup: name -> id; valid: id exists and has the expected type.
        internal bool Resolve(Func<bool> ready, Func<string, int> lookup, Func<int, bool> valid)
        {
            if (Status == State.Valid) return true;
            if (Status == State.Missing || !ready()) return false;
            int id = lookup(name);
            if (!valid(id)) { Status = State.Missing; return false; }
            Id = id;
            Status = State.Valid;
            return true;
        }

        internal bool Is(int classId) { return Status == State.Valid && classId == Id; }
    }
}
