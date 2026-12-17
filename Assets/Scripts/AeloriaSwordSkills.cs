namespace Aeloria
{
    // IDs, path order and parents are persisted in chronicles. Leave existing IDs in
    // place; changes to balance and names do not require a save migration.
    internal static class AeloriaSwordSkills
    {
        internal const int PathCount = 4, SkillsPerPath = 20;
        internal static readonly string[] Paths = { "Vanguard", "Duelist", "Warden", "Spellblade" };
        internal static readonly string[] PathDescriptions = {
            "Heavy sweeps, staggering blows, and shield-breakers.",
            "Quick cuts, precise lunges, and footwork.",
            "Restorative steel, restraining cuts, and defensive counters.",
            "Chill, bind, or stagger with enchanted sword forms."
        };

        // Values match the three existing directional blade poses.
        internal enum Form { Sweep = 0, Backhand = 1, Chop = 2 }
        internal enum HitEffect { None, Stagger, GuardBreak, Chill, Root, Mend }

        internal sealed class Skill
        {
            internal readonly int Id, Prerequisite, Tier, Lane, StaminaCost;
            internal readonly string Name, Description;
            internal readonly Form Form;
            internal readonly HitEffect Effect;
            // Distances are in world meters, Arc is a half-angle in degrees, Windup
            // multiplies the base swing, and EffectPower is seconds except Mend (HP).
            internal readonly float Cooldown, Damage, Reach, Arc, Windup, Step, EffectPower;
            internal int Path { get { return Id / SkillsPerPath; } }

            internal Skill(int id, int prerequisite, int tier, int lane, string name, string description,
                Form form, int staminaCost, float cooldown, float damage, float reach,
                float arc, float windup, float step, HitEffect effect, float effectPower)
            {
                Id = id; Prerequisite = prerequisite; Tier = tier; Lane = lane;
                Name = name; Description = description; Form = form; StaminaCost = staminaCost;
                Cooldown = cooldown; Damage = damage; Reach = reach; Arc = arc;
                Windup = windup; Step = step; Effect = effect; EffectPower = effectPower;
            }
        }

        internal static readonly Skill[] All =
        {
            // Vanguard. The lanes are interleaved by rank so IDs and the grid agree.
            new Skill(0, -1, 0, -1, "Gatebreaker", "A measured sweep that checks the first rush.",
                Form.Sweep, 11, 4.4f, 27f, 2.85f, 67f, 0.96f, 0.35f, HitEffect.Stagger, 0.22f),
            new Skill(1, 0, 1, 0, "Iron Shoulder", "Step in with a close backhand that stumbles a foe.",
                Form.Backhand, 13, 5f, 32f, 2.15f, 51f, 0.9f, 0.82f, HitEffect.Stagger, 0.38f),
            new Skill(2, 0, 1, 1, "Bellcourt Sweep", "Clear both sides of the road with a long, wide swing.",
                Form.Sweep, 15, 6.2f, 31f, 3.35f, 109f, 1.04f, 0.16f, HitEffect.None, 0f),
            new Skill(3, 0, 1, 2, "Split the Shield", "A narrow chop meant to break a raised guard.",
                Form.Chop, 17, 7f, 34f, 2.7f, 29f, 1.07f, 0.25f, HitEffect.GuardBreak, 0.55f),
            new Skill(4, 1, 2, 0, "Mason's Hammer", "Put your weight into an overhead that briefly staggers.",
                Form.Chop, 18, 7.7f, 47f, 2.65f, 36f, 1.18f, 0.08f, HitEffect.Stagger, 0.52f),
            new Skill(5, 2, 2, 1, "Wheel of Iron", "Turn a broad backhand through enemies on the flanks.",
                Form.Backhand, 20, 8.6f, 36f, 3.3f, 133f, 1.06f, 0.22f, HitEffect.None, 0f),
            new Skill(6, 3, 2, 2, "Rivet Splitter", "Rush a shielded target with a fiercely focused cut.",
                Form.Chop, 21, 8.8f, 41f, 3.08f, 22f, 0.99f, 1.04f, HitEffect.GuardBreak, 0.82f),
            new Skill(7, 4, 3, 0, "Rampart Blow", "Drive forward with a heavy knock to hold a choke point.",
                Form.Sweep, 24, 9.8f, 49f, 2.95f, 50f, 1.17f, 0.9f, HitEffect.Stagger, 0.67f),
            new Skill(8, 5, 3, 1, "Millstone Turn", "Take a slow step and catch a crowd in a near-circle.",
                Form.Backhand, 27, 11.1f, 44f, 3.65f, 145f, 1.22f, 0.45f, HitEffect.None, 0f),
            new Skill(9, 6, 3, 2, "Hammer the Hinge", "A broad overhead breaks a guard without a long run-up.",
                Form.Chop, 26, 10.4f, 53f, 2.76f, 49f, 1.1f, 0.1f, HitEffect.GuardBreak, 1.05f),
            new Skill(10, 7, 4, 0, "Oath of Stone", "A planted swing that buys room with a longer stagger.",
                Form.Sweep, 29, 12.5f, 55f, 3.18f, 65f, 1.28f, 0f, HitEffect.Stagger, 0.91f),
            new Skill(11, 8, 4, 1, "Two-Gate Cleave", "Take both front quarters in one deliberate heavy sweep.",
                Form.Sweep, 31, 13.2f, 53f, 4.03f, 114f, 1.29f, 0.21f, HitEffect.None, 0f),
            new Skill(12, 9, 4, 2, "Shatter Plate", "Commit to a narrow, high-damage guard-breaking chop.",
                Form.Chop, 33, 14.2f, 65f, 2.85f, 29f, 1.29f, 0.28f, HitEffect.GuardBreak, 1.21f),
            new Skill(13, 10, 5, 0, "Ashward Ram", "Lunge into the front rank and stagger what you catch.",
                Form.Backhand, 35, 14.8f, 62f, 3.1f, 59f, 1.09f, 1.65f, HitEffect.Stagger, 0.98f),
            new Skill(14, 11, 5, 1, "Wagon Wheel", "A nearly circular backhand for being outnumbered.",
                Form.Backhand, 37, 15.7f, 59f, 4.09f, 150f, 1.37f, 0.14f, HitEffect.None, 0f),
            new Skill(15, 12, 5, 2, "Keystone Drop", "The long windup pays off against a braced target.",
                Form.Chop, 38, 16.3f, 72f, 3.13f, 40f, 1.43f, 0.35f, HitEffect.GuardBreak, 1.39f),
            new Skill(16, 13, 6, 0, "Siegebell", "The long, crushing sweep shakes enemies out of their rhythm.",
                Form.Sweep, 42, 18.6f, 70f, 3.83f, 78f, 1.29f, 0.56f, HitEffect.Stagger, 1.12f),
            new Skill(17, 14, 6, 1, "The Last Palisade", "Cleave a wide, deep arc when a whole line closes in.",
                Form.Sweep, 44, 19.8f, 68f, 4.62f, 139f, 1.42f, 0f, HitEffect.None, 0f),
            new Skill(18, 15, 6, 2, "Break the Bastion", "Crack a stubborn defense with a powerful centerline blow.",
                Form.Chop, 45, 20.4f, 84f, 3.36f, 33f, 1.38f, 0.64f, HitEffect.GuardBreak, 1.65f),
            new Skill(19, 16, 7, 0, "The Iron Procession", "Advance behind a sweeping strike that staggers a crowd.",
                Form.Backhand, 51, 23f, 80f, 4.25f, 112f, 1.37f, 1.18f, HitEffect.Stagger, 1.33f),

            // Duelist. The lanes are interleaved by rank so IDs and the grid agree.
            new Skill(20, -1, 0, -1, "First Measure", "A fast, narrow cut that closes the first step.",
                Form.Chop, 9, 3.4f, 24f, 2.62f, 28f, 0.77f, 0.64f, HitEffect.None, 0f),
            new Skill(21, 20, 1, 0, "Needlepoint", "Step straight in for a deep cut with little side reach.",
                Form.Chop, 11, 4f, 29f, 3.04f, 19f, 0.78f, 1.06f, HitEffect.None, 0f),
            new Skill(22, 20, 1, 1, "Turn the Wrist", "A quick angled backhand knocks defenses out of position.",
                Form.Backhand, 12, 4.9f, 26f, 2.4f, 49f, 0.75f, 0.38f, HitEffect.GuardBreak, 0.39f),
            new Skill(23, 20, 1, 2, "Borrowed Step", "A mobile sweep covers an approach from either side.",
                Form.Sweep, 12, 4.6f, 24f, 2.48f, 77f, 0.73f, 1.23f, HitEffect.None, 0f),
            new Skill(24, 21, 2, 0, "Reedwater Pass", "A second step adds reach without widening the blow.",
                Form.Chop, 17, 6.6f, 38f, 3.34f, 22f, 0.91f, 1.57f, HitEffect.None, 0f),
            new Skill(25, 22, 2, 1, "Pocket of Silence", "A tight backhand clips an attacker before the next move.",
                Form.Backhand, 16, 6.4f, 34f, 2.44f, 43f, 0.73f, 0.49f, HitEffect.Stagger, 0.35f),
            new Skill(26, 23, 2, 2, "Pilgrim's Slip", "Glide forward into a wide, low slash.",
                Form.Sweep, 16, 6.7f, 31f, 2.58f, 92f, 0.81f, 1.88f, HitEffect.None, 0f),
            new Skill(27, 24, 3, 0, "Clock-Hand Thrust", "Trade width for a precise strike through a small gap.",
                Form.Chop, 22, 8.4f, 48f, 3.92f, 17f, 0.93f, 1.47f, HitEffect.None, 0f),
            new Skill(28, 25, 3, 1, "Cut on the Turn", "The sharp backhand opens a defender on the move.",
                Form.Backhand, 21, 8.6f, 43f, 2.68f, 58f, 0.78f, 0.77f, HitEffect.GuardBreak, 0.64f),
            new Skill(29, 26, 3, 2, "Skipstone", "Cross open ground and clip enemies across a wide angle.",
                Form.Sweep, 23, 9.4f, 40f, 2.58f, 104f, 0.84f, 2.46f, HitEffect.None, 0f),
            new Skill(30, 27, 4, 0, "The Thin Line", "Travel toward a distant foe in one precise cut.",
                Form.Chop, 27, 11.2f, 58f, 3.42f, 19f, 0.87f, 2.46f, HitEffect.None, 0f),
            new Skill(31, 28, 4, 1, "False Retreat", "A fast return cut staggers anything crowding the blade.",
                Form.Backhand, 27, 11.6f, 52f, 2.88f, 65f, 0.8f, 0.54f, HitEffect.Stagger, 0.48f),
            new Skill(32, 29, 4, 2, "Dancer at Reedwater", "Race into a broad sweep across the front.",
                Form.Sweep, 29, 12.3f, 47f, 3.03f, 111f, 0.83f, 2.94f, HitEffect.None, 0f),
            new Skill(33, 30, 5, 0, "Candle Snuffer", "Close in on one target and leave no room for a guard.",
                Form.Chop, 33, 14.5f, 64f, 3.6f, 21f, 0.92f, 2.61f, HitEffect.GuardBreak, 0.8f),
            new Skill(34, 31, 5, 1, "Velvet Reversal", "A quick, wide backhand punishes a turned shield.",
                Form.Backhand, 32, 13.8f, 60f, 3.21f, 83f, 0.76f, 0.96f, HitEffect.GuardBreak, 0.88f),
            new Skill(35, 32, 5, 2, "Swallow's Turn", "Sweep hard from a long rushing start.",
                Form.Sweep, 34, 14.9f, 56f, 3.39f, 118f, 0.82f, 3.4f, HitEffect.None, 0f),
            new Skill(36, 33, 6, 0, "Horizon Puncture", "A long lunge and a pinpoint hit against an exposed foe.",
                Form.Chop, 39, 17.2f, 77f, 3.63f, 17f, 0.89f, 3.54f, HitEffect.None, 0f),
            new Skill(37, 34, 6, 1, "The Unseen Hand", "Beat a nearby defense with a swift, large backhand.",
                Form.Backhand, 39, 17.8f, 69f, 3.38f, 97f, 0.72f, 0.82f, HitEffect.GuardBreak, 1.18f),
            new Skill(38, 35, 6, 2, "Fleet of Foot", "Cross a full lane before a wide sweep with short recoil.",
                Form.Sweep, 40, 18.1f, 66f, 3.48f, 125f, 0.75f, 3.75f, HitEffect.None, 0f),
            new Skill(39, 36, 7, 0, "One Mortal Breath", "A maximal lunge, a hairline cut, and a brief stagger.",
                Form.Chop, 46, 21.5f, 86f, 3.53f, 15f, 0.76f, 4f, HitEffect.Stagger, 0.85f),

            // Warden. The lanes are interleaved by rank so IDs and the grid agree.
            new Skill(40, -1, 0, -1, "Shelter Cut", "A short sword stroke restores a little health on contact.",
                Form.Sweep, 13, 6.2f, 23f, 2.61f, 61f, 1.04f, 0.12f, HitEffect.Mend, 4f),
            new Skill(41, 40, 1, 0, "Hearth Guard", "An economical backhand mends you when it connects.",
                Form.Backhand, 15, 7.1f, 25f, 2.46f, 53f, 0.96f, 0.38f, HitEffect.Mend, 5f),
            new Skill(42, 40, 1, 1, "Threshold Nail", "Pin a lesser foe in place with a short committed chop.",
                Form.Chop, 14, 6.7f, 26f, 2.75f, 27f, 1.07f, 0.26f, HitEffect.Root, 0.62f),
            new Skill(43, 40, 1, 2, "The Bell Answers", "A defensive sweep briefly staggers the attackers in front.",
                Form.Sweep, 15, 7.4f, 29f, 2.74f, 83f, 1.02f, 0f, HitEffect.Stagger, 0.38f),
            new Skill(44, 41, 2, 0, "Pilgrim's Salve", "A patient close cut mends more on a clean contact.",
                Form.Chop, 18, 9.1f, 33f, 2.52f, 32f, 1.13f, 0.1f, HitEffect.Mend, 7f),
            new Skill(45, 42, 2, 1, "Doorpost Seal", "Catch the front rank in a wider restraining cut.",
                Form.Sweep, 20, 9.6f, 31f, 3.02f, 74f, 1.08f, 0.18f, HitEffect.Root, 0.84f),
            new Skill(46, 43, 2, 2, "Lamplighter's Rebuke", "Knock back a rhythm with a precise rising backhand.",
                Form.Backhand, 19, 9.3f, 39f, 2.73f, 51f, 0.95f, 0.4f, HitEffect.Stagger, 0.62f),
            new Skill(47, 44, 3, 0, "Rite of Return", "Heal on contact while sweeping a wide front.",
                Form.Sweep, 24, 11.7f, 36f, 2.99f, 89f, 1.13f, 0.28f, HitEffect.Mend, 9f),
            new Skill(48, 45, 3, 1, "Stone Absolution", "A short, forceful chop pins a lesser foe longer.",
                Form.Chop, 24, 11.7f, 43f, 2.7f, 39f, 1.16f, 0.15f, HitEffect.Root, 1.16f),
            new Skill(49, 46, 3, 2, "Gong at Dusk", "A planted wide swing staggers attackers across a doorway.",
                Form.Sweep, 26, 12f, 45f, 3.02f, 105f, 1.17f, 0f, HitEffect.Stagger, 0.78f),
            new Skill(50, 47, 4, 0, "Mend by Steel", "A heavy cleaving blow restores meaningful health.",
                Form.Backhand, 28, 13.6f, 46f, 3.1f, 83f, 1.16f, 0.27f, HitEffect.Mend, 11f),
            new Skill(51, 48, 4, 1, "Chapel Threshold", "Set a restraining line through enemies approaching together.",
                Form.Backhand, 29, 13.9f, 43f, 3.23f, 94f, 1.1f, 0.23f, HitEffect.Root, 1.34f),
            new Skill(52, 49, 4, 2, "Turn the Trespasser", "A short step and wide counterstroke stagger the front.",
                Form.Backhand, 29, 14f, 52f, 3.14f, 69f, 1.04f, 0.95f, HitEffect.Stagger, 0.86f),
            new Skill(53, 50, 5, 0, "Saint's Errand", "Close a small gap with a strong restorative strike.",
                Form.Chop, 33, 16f, 56f, 2.91f, 41f, 1.15f, 1.12f, HitEffect.Mend, 14f),
            new Skill(54, 51, 5, 1, "The Barred Arch", "Pin a cluster of lesser foes with a deep, sweeping cut.",
                Form.Sweep, 35, 16.5f, 52f, 3.77f, 107f, 1.24f, 0.19f, HitEffect.Root, 1.63f),
            new Skill(55, 52, 5, 2, "The Still Hour", "A deliberate overhead halts an attacker for a longer beat.",
                Form.Chop, 34, 16.1f, 63f, 3.13f, 52f, 1.2f, 0.34f, HitEffect.Stagger, 1.08f),
            new Skill(56, 53, 6, 0, "Refuge in Steel", "A measured cleave restores a substantial amount on a hit.",
                Form.Sweep, 40, 19.6f, 63f, 3.53f, 94f, 1.26f, 0.38f, HitEffect.Mend, 18f),
            new Skill(57, 54, 6, 1, "Grave Door", "A wide backhand roots lesser foes bearing down together.",
                Form.Backhand, 41, 20f, 61f, 3.6f, 120f, 1.17f, 0.27f, HitEffect.Root, 1.92f),
            new Skill(58, 55, 6, 2, "Ashward's Answer", "Weather a rush with a stagger across a wide arc.",
                Form.Sweep, 42, 20.3f, 69f, 3.69f, 116f, 1.28f, 0.21f, HitEffect.Stagger, 1.3f),
            new Skill(59, 56, 7, 0, "The Last Sanctuary", "Stand your ground and recover health with a broad, heavy hit.",
                Form.Backhand, 49, 23.8f, 73f, 3.84f, 124f, 1.31f, 0f, HitEffect.Mend, 23f),

            // Spellblade. The lanes are interleaved by rank so IDs and the grid agree.
            new Skill(60, -1, 0, -1, "Rimfrost Etch", "Draw chill along the edge of a deliberate cut.",
                Form.Sweep, 13, 5.5f, 26f, 3.15f, 72f, 1.04f, 0.2f, HitEffect.Chill, 0.75f),
            new Skill(61, 60, 1, 0, "Glaze the Blade", "A quick backhand chills enemies at the edge of your reach.",
                Form.Backhand, 15, 6.8f, 27f, 3.16f, 64f, 0.94f, 0.32f, HitEffect.Chill, 0.99f),
            new Skill(62, 60, 1, 1, "Bramble Etch", "A fine cut fixes a lesser foe’s feet to the ground.",
                Form.Chop, 16, 7.1f, 29f, 3.04f, 29f, 1f, 0.23f, HitEffect.Root, 0.68f),
            new Skill(63, 60, 1, 2, "Ashspark Slash", "A flash at contact staggers enemies in a broad sweep.",
                Form.Sweep, 16, 7.3f, 32f, 3.34f, 93f, 1.05f, 0.1f, HitEffect.Stagger, 0.34f),
            new Skill(64, 61, 2, 0, "Winter Rill", "Thrust a long cold edge toward a target at midrange.",
                Form.Chop, 20, 8.9f, 38f, 4.1f, 22f, 1.13f, 0.37f, HitEffect.Chill, 1.21f),
            new Skill(65, 62, 2, 1, "Lattice of Thorns", "The blade drags a restraining arc across the front.",
                Form.Sweep, 21, 9.3f, 34f, 3.57f, 95f, 1.1f, 0.29f, HitEffect.Root, 0.91f),
            new Skill(66, 63, 2, 2, "Static Wake", "Carve a bright backhand that staggers foes along an arc.",
                Form.Backhand, 22, 9.6f, 40f, 3.44f, 78f, 0.98f, 0.56f, HitEffect.Stagger, 0.54f),
            new Skill(67, 64, 3, 0, "Hoarfrost Ribbon", "Chill enemies on the flanks with a long backhand.",
                Form.Backhand, 26, 11.5f, 45f, 3.81f, 114f, 1.14f, 0.31f, HitEffect.Chill, 1.49f),
            new Skill(68, 65, 3, 1, "Vinewake", "Advance behind a narrow cut that binds a lesser foe.",
                Form.Chop, 26, 11.9f, 45f, 3.88f, 30f, 1.05f, 1.31f, HitEffect.Root, 1.27f),
            new Skill(69, 66, 3, 2, "Emberglass Bite", "An enchanted chop splits guard with sharp impact.",
                Form.Chop, 28, 12.7f, 50f, 3.52f, 37f, 1.18f, 0.39f, HitEffect.GuardBreak, 0.78f),
            new Skill(70, 67, 4, 0, "Whitewater Arc", "Spread chill over a long sweep aimed into a mob.",
                Form.Sweep, 31, 13.8f, 48f, 4.28f, 106f, 1.24f, 0.28f, HitEffect.Chill, 1.77f),
            new Skill(71, 68, 4, 1, "Underkeep Net", "Reach widely with a restraining slice across the floor.",
                Form.Backhand, 33, 14.6f, 49f, 4.12f, 120f, 1.18f, 0.25f, HitEffect.Root, 1.49f),
            new Skill(72, 69, 4, 2, "Cinder Halo", "Throw a broad enchanted turn that breaks a crowd's rhythm.",
                Form.Sweep, 34, 14.9f, 54f, 3.88f, 134f, 1.14f, 0.45f, HitEffect.Stagger, 0.8f),
            new Skill(73, 70, 5, 0, "Rimeglass Needle", "Drive a deep point of cold into one distant target.",
                Form.Chop, 36, 16.2f, 60f, 4.83f, 19f, 1.16f, 0.92f, HitEffect.Chill, 2.11f),
            new Skill(74, 71, 5, 1, "Briar Fathom", "Cast a very wide restraining cleave against lesser foes.",
                Form.Sweep, 39, 17.5f, 56f, 4.34f, 133f, 1.26f, 0.13f, HitEffect.Root, 1.77f),
            new Skill(75, 72, 5, 2, "Meridian Flare", "A long, bright overhead burns through a raised guard.",
                Form.Chop, 40, 18.2f, 67f, 4.18f, 42f, 1.31f, 0.65f, HitEffect.GuardBreak, 1.29f),
            new Skill(76, 73, 6, 0, "Glacier's Edge", "A great cold sweep catches a distant, wide front.",
                Form.Backhand, 44, 20.2f, 66f, 4.76f, 119f, 1.27f, 0.3f, HitEffect.Chill, 2.45f),
            new Skill(77, 74, 6, 1, "Blackthorn Crown", "Hold a wide pack of lesser foes beneath an extended blade.",
                Form.Sweep, 45, 20.8f, 64f, 4.72f, 138f, 1.25f, 0.25f, HitEffect.Root, 2.16f),
            new Skill(78, 75, 6, 2, "Furnace of Glass", "Drive shimmering steel into a defense at long reach.",
                Form.Chop, 46, 21.2f, 76f, 4.43f, 43f, 1.35f, 0.75f, HitEffect.GuardBreak, 1.59f),
            new Skill(79, 76, 7, 0, "Seam of Winter", "Span the far front in one devastating slash that chills the pack.",
                Form.Sweep, 53, 24.4f, 77f, 5.08f, 132f, 1.34f, 0.56f, HitEffect.Chill, 2.82f),
        };

        internal static Skill Find(int id)
        {
            return id >= 0 && id < All.Length ? All[id] : null;
        }
    }
}
