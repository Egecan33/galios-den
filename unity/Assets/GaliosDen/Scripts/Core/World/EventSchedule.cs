using System;
using System.Collections.Generic;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.World
{
    /// <summary>What one floor holds: its biome, its tier and whether slot 3 is an event room.</summary>
    public sealed class FloorPlan
    {
        public FloorPlan(int floor, MinigameId? eventRoom)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            Floor = floor;
            Biome = BiomeCatalog.BiomeFor(floor);
            Tier = BiomeCatalog.TierFor(floor);
            IsBossFloor = Balance.IsBossFloor(floor);
            if (IsBossFloor && eventRoom.HasValue) throw new ArgumentException("A boss floor has no event room.", nameof(eventRoom));
            EventRoom = eventRoom;
        }

        public int Floor { get; }

        public BiomeId Biome { get; }

        public int Tier { get; }

        public bool IsBossFloor { get; }

        /// <summary>The minigame in slot <see cref="EventSchedule.EventSlot"/>, or null when it is a fight.</summary>
        public MinigameId? EventRoom { get; }

        public bool HasEvent => EventRoom.HasValue;

        public bool IsEventSlot(int slot) => HasEvent && slot == EventSchedule.EventSlot;
    }

    /// <summary>
    /// Decides the event rooms of one run, floor by floor. A floor without a
    /// boss turns its third slot into an event room 45% of the time, and
    /// always when the previous such floor had none, so two floors in a row
    /// never pass without one. Boss floors never have one and do not break
    /// the chain. Over a long run that is about 64.5% of non-boss floors.
    /// <para>One schedule per run; plan floors in the order they are reached.</para>
    /// </summary>
    public sealed class EventSchedule
    {
        public const int EventSlot = 3;
        public const int EventPercent = 45;

        /// <summary>Weight of a biome's signature rooms (two or three); every other room weighs 1.</summary>
        public const int SignatureWeight = 3;

        public const int BaseWeight = 1;

        private static readonly MinigameId[] Rooms = (MinigameId[])Enum.GetValues(typeof(MinigameId));

        private readonly bool _enabled;
        private bool _previousHadEvent = true;

        /// <param name="enabled">False for modes without events and under the No Rest curse.</param>
        /// <param name="eventRoomScale">Multiplies the 45% roll (Collector 2, so 90%); capped at 100.</param>
        public EventSchedule(bool enabled = true, double eventRoomScale = 1)
        {
            if (eventRoomScale <= 0) throw new ArgumentOutOfRangeException(nameof(eventRoomScale));
            _enabled = enabled;
            Percent = Math.Min(100, (int)Math.Round(EventPercent * eventRoomScale, MidpointRounding.AwayFromZero));
        }

        /// <summary>Chance an unforced floor holds an event room in this run.</summary>
        public int Percent { get; }

        /// <summary>Whether the last floor that could hold a room did (a saved descent keeps the chain).</summary>
        internal bool PreviousHadEvent
        {
            get => _previousHadEvent;
            set => _previousHadEvent = value;
        }

        public FloorPlan Plan(int floor, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            if (!_enabled || Balance.IsBossFloor(floor)) return new FloorPlan(floor, null);

            bool forced = !_previousHadEvent;
            bool hasEvent = forced || random.Percent(Percent);
            _previousHadEvent = hasEvent;
            return new FloorPlan(floor, hasEvent ? PickRoom(BiomeCatalog.BiomeFor(floor), random) : (MinigameId?)null);
        }

        /// <summary>A room for the biome, its signature rooms three times as likely as the rest.</summary>
        public static MinigameId PickRoom(BiomeId biome, IRandom random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            int total = 0;
            foreach (var room in Rooms) total += RoomWeight(biome, room);
            int roll = random.Range(1, total);
            foreach (var room in Rooms)
            {
                roll -= RoomWeight(biome, room);
                if (roll <= 0) return room;
            }

            throw new InvalidOperationException("Weighted roll fell off the room table.");
        }

        public static int RoomWeight(BiomeId biome, MinigameId room)
        {
            IReadOnlyList<MinigameId> signature = BiomeCatalog.Get(biome).SignatureRooms;
            for (int i = 0; i < signature.Count; i++)
            {
                if (signature[i] == room) return SignatureWeight;
            }

            return BaseWeight;
        }
    }
}
