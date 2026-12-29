using System;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using UnityEngine;

namespace GaliosDen.Game.Platform
{
    /// <summary>The device's side of the cloud save: the family in play, its code, and the notes kept beside its save.</summary>
    public sealed class CloudHouse : ICloudHouse
    {
        private readonly Progression _family;
        private readonly SaveService _saves;

        public CloudHouse(Progression family, SaveService saves)
        {
            _family = family ?? throw new ArgumentNullException(nameof(family));
            _saves = saves ?? throw new ArgumentNullException(nameof(saves));
        }

        public bool On => _family.OnlineBoards;

        public int Descents => _family.Runs;

        public string Stored => _saves.CloudText;

        public long Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        public string Write() => _saves.WriteCode(_family);

        public bool Store(string text) => _saves.KeepCloud(text);

        public bool Same(string code)
        {
            var house = _saves.ReadCode(code);
            return house.Problem == BackupProblem.None && Settled(house.Save) == Settled(_family.ToSaveData());
        }

        private string Settled(SaveData save) => JsonUtility.ToJson(HouseMatch.Settled(_family, save));
    }
}
