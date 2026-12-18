using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace CalHacks
{
    /// <summary>
    /// A ride never collides with its own rider. B's CharacterController follows a moving drawing one frame behind it,
    /// and physics treats that capsule as immovable, so a fast ride (a rocket) ran into B, stalled under B, and was
    /// shoved sideways, which could wedge it against a wall. Contacts between B and the ride B is on are dropped. B's
    /// own movement still stands on the ride, and triggers (checkpoints, the exit) still see B.
    /// </summary>
    public static class RideContacts
    {
        static int riderId;
        static readonly HashSet<int> rideColliders = new HashSet<int>();
        static readonly List<Collider> flagged = new List<Collider>();
        static Object ride;
        static bool hooked;

        /// <summary>The ride that <paramref name="rider"/> is on now, or null. Call before each physics step.</summary>
        public static void Sync(Collider rider, Component current)
        {
            var id = rider != null ? rider.GetInstanceID() : 0;
            if (current == ride && id == riderId) return;
            Clear();
            if (rider == null || current == null) return;
            if (!hooked)
            {
                Physics.ContactModifyEvent += Modify;
                hooked = true;
            }
            riderId = id;
            ride = current;
            foreach (var collider in current.GetComponentsInChildren<Collider>())
            {
                collider.hasModifiableContacts = true;
                flagged.Add(collider);
                rideColliders.Add(collider.GetInstanceID());
            }
        }

        /// <summary>Whether contacts between these two colliders are being dropped (for tests).</summary>
        public static bool Ignores(Collider a, Collider b) =>
            a != null && b != null && Pair(a.GetInstanceID(), b.GetInstanceID());

        static void Clear()
        {
            foreach (var collider in flagged)
            {
                if (collider != null) collider.hasModifiableContacts = false;
            }
            flagged.Clear();
            rideColliders.Clear();
            riderId = 0;
            ride = null;
        }

        static bool Pair(int a, int b) =>
            riderId != 0 && (a == riderId && rideColliders.Contains(b) || b == riderId && rideColliders.Contains(a));

        // Runs inside the physics step, possibly off the main thread. The set is only written in Sync, between steps.
        static void Modify(PhysicsScene scene, NativeArray<ModifiableContactPair> pairs)
        {
            if (riderId == 0) return;
            for (var i = 0; i < pairs.Length; i++)
            {
                var pair = pairs[i];
                if (!Pair(pair.colliderInstanceID, pair.otherColliderInstanceID)) continue;
                for (var c = 0; c < pair.contactCount; c++) pair.IgnoreContact(c);
            }
        }
    }
}
