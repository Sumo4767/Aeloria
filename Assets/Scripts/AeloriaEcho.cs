using System;

namespace Aeloria
{
    /// <summary>
    /// Per-world memory for the Solvath Ashward encounter. Store this on the world save,
    /// not in shared preferences. A fresh world starts with a fresh instance.
    /// Encounter spawning, checkpoint timing, and ally actions are handled by the scene.
    /// </summary>
    [Serializable]
    public sealed class AeloriaEcho
    {
        // Values are stable because Unity serializes the underlying integers.
        public enum Magic { Unmarked = 0, Ember = 1, Frost = 2, Storm = 3, Root = 4 }
        public enum Stage
        {
            FirstEncounter = 0, Adapting = 1, ReturnEncounter = 2, AwaitingChoice = 3,
            Executed = 4, Fractured = 5, Bound = 6, Tethered = 7
        }
        public enum Choice { Execute = 0, Fracture = 1, Bind = 2, Tether = 3 }

        public const string FirstName = "Vaelen of the Sundered Choir";
        public const int MaxScoutRank = 3;

        public Stage stage;
        public Magic lastDefeatMagic;
        public int scoutRank;
        public int playerDeaths;

        public bool TryRecordFirstDefeat(Magic lastMagic)
        {
            if (stage != Stage.FirstEncounter) return false;
            lastDefeatMagic = KnownMagic(lastMagic);
            stage = Stage.Adapting;
            return true;
        }

        // Call when the returning encounter actually spawns, so loading in Adapting
        // can still present the return. In ReturnEncounter, respawn without advancing it.
        public bool TryBeginReturn()
        {
            if (stage != Stage.Adapting) return false;
            stage = Stage.ReturnEncounter;
            return true;
        }

        public bool TryRecordReturnDefeat()
        {
            if (stage != Stage.ReturnEncounter) return false;
            stage = Stage.AwaitingChoice;
            return true;
        }

        public bool TryResolve(Choice choice)
        {
            if (stage != Stage.AwaitingChoice) return false;
            switch (choice)
            {
                case Choice.Execute: stage = Stage.Executed; return true;
                case Choice.Fracture: stage = Stage.Fractured; return true;
                case Choice.Bind: stage = Stage.Bound; return true;
                case Choice.Tether: stage = Stage.Tethered; return true;
                default: return false;
            }
        }

        public bool HasBoundAlly { get { return stage == Stage.Bound; } }
        public bool IsTethered { get { return stage == Stage.Tethered; } }
        public bool IsResolved
        {
            get { return stage == Stage.Executed || stage == Stage.Fractured || stage == Stage.Bound || stage == Stage.Tethered; }
        }

        // Returns whether the scout earned a new rank. Count actual deaths, not retries.
        public bool RecordPlayerDeath()
        {
            if (playerDeaths < int.MaxValue) playerDeaths = Math.Max(0, playerDeaths) + 1;
            scoutRank = Math.Max(0, Math.Min(scoutRank, MaxScoutRank));
            if (scoutRank == MaxScoutRank) return false;
            scoutRank++;
            return true;
        }

        public string ScoutName
        {
            get
            {
                if (scoutRank <= 0) return "Rill, Choir Scout";
                if (scoutRank == 1) return "Rill, Trail Hunter";
                if (scoutRank == 2) return "Rill, Thorn Warden";
                return "Rill, Captain of the Sundered Choir";
            }
        }

        public string DisplayName
        {
            get
            {
                if (stage == Stage.FirstEncounter || stage == Stage.Adapting) return FirstName;
                switch (KnownMagic(lastDefeatMagic))
                {
                    case Magic.Ember: return "Vaelen the Coal-Moss";
                    case Magic.Frost: return "Vaelen the Rimeveined";
                    case Magic.Storm: return "Vaelen the Earthbound";
                    case Magic.Root: return "Vaelen the Thorn-Shed";
                    default: return "Vaelen the Barkbound";
                }
            }
        }

        public string Scars
        {
            get
            {
                if (stage == Stage.FirstEncounter) return "";
                switch (KnownMagic(lastDefeatMagic))
                {
                    case Magic.Ember: return "Black jungle moss seals his burns. Frost can split the charred shell.";
                    case Magic.Frost: return "Pale moss fills the frost cracks across his chest. Ember can burn it away.";
                    case Magic.Storm: return "Living roots carry the lightning out of his split shoulder. Root magic can turn them against him.";
                    case Magic.Root: return "He sheds the vine-torn bark from his limbs. Storm can hit the scars before the bark grows back.";
                    default: return "Bands of jungle moss knit his old wounds into bark plates. Ember can peel them back.";
                }
            }
        }

        public Magic CounterMagic
        {
            get
            {
                switch (KnownMagic(lastDefeatMagic))
                {
                    case Magic.Ember: return Magic.Frost;
                    case Magic.Frost: return Magic.Ember;
                    case Magic.Storm: return Magic.Root;
                    case Magic.Root: return Magic.Storm;
                    default: return Magic.Ember;
                }
            }
        }

        // Apply only to damage dealt to Vaelen during his returning fight.
        public float DamageMultiplier(Magic incoming)
        {
            if (stage != Stage.ReturnEncounter) return 1f;
            Magic method = KnownMagic(incoming);
            if (method == KnownMagic(lastDefeatMagic)) return .55f;
            return method == CounterMagic ? 1.25f : 1f;
        }

        private static Magic KnownMagic(Magic magic)
        {
            int value = (int) magic;
            return value >= (int)Magic.Unmarked && value <= (int)Magic.Root ? magic : Magic.Unmarked;
        }
    }
}
