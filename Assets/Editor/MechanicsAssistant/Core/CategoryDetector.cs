using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MechanicsAssistant.Core
{
    /// <summary>
    /// Detects the category of generated game mechanics code by analyzing keyword patterns.
    /// </summary>
    public static class CategoryDetector
    {
        /// <summary>
        /// Mechanical category types for organizing generated scripts.
        /// </summary>
        public enum MechanicCategory
        {
            Movement,
            Physics,
            Interaction
        }

        // Pre-compiled regex patterns for each keyword (cached for performance)
        private static readonly Regex[] MovementPatterns = new[]
        {
            new Regex(@"\bvelocity\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\brigidbody\.velocity\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\btransform\.translate\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\btransform\.position\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bmovetowards\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\blerp\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bforces\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bmomentum\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bacceleration\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bspeed\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bdirection\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bmoveDirection\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bmovementInput\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bsprint\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bdash\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bwallrun\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bparkour\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bslide\b", RegexOptions.Compiled | RegexOptions.IgnoreCase)
        };

        private static readonly Regex[] PhysicsPatterns = new[]
        {
            new Regex(@"\brigidbody\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bphysics\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\baddforce\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\brbody\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\brb\.", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bphysics\.overlapsphere\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bphysics\.raycast\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bphysics\.checkbox\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bcollider\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bjoint\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bconstraint\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bgravity\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bmass\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bdrag\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bangularvelocity\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\btorque\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bfixedupdate\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bcloth\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bfabricphysics\b", RegexOptions.Compiled | RegexOptions.IgnoreCase)
        };

        private static readonly Regex[] InteractionPatterns = new[]
        {
            new Regex(@"\bontriggerenter\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\boncolliderenter\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bonmousedown\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bontriggerstay\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\boncollisionstay\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\binteract\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bpickup\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\btrigger\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bcollider\.ontrigger\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\boninput\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bonkeydown\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bonispectorupdate\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\binputfield\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bbutton\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bdoor\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bliver\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bswitch\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bprompt\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bdialog\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\bui\b", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"\buielement\b", RegexOptions.Compiled | RegexOptions.IgnoreCase)
        };

        /// <summary>
        /// Detects the category of a given C# script by analyzing its content for category-specific keywords.
        /// </summary>
        /// <param name="code">The C# code to analyze</param>
        /// <returns>Detected category (defaults to Interaction if uncertain)</returns>
        public static MechanicCategory DetectCategory(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return MechanicCategory.Interaction;

            // Count keyword matches per category
            int movementCount = CountKeywordMatches(code, MovementPatterns);
            int physicsCount = CountKeywordMatches(code, PhysicsPatterns);
            int interactionCount = CountKeywordMatches(code, InteractionPatterns);

            // Physics is highest priority (most specific)
            if (physicsCount > movementCount && physicsCount > interactionCount && physicsCount > 0)
                return MechanicCategory.Physics;

            // Movement is next priority
            if (movementCount > interactionCount && movementCount > 0)
                return MechanicCategory.Movement;

            // Interaction is default fallback for ambiguous or UI-heavy code
            return MechanicCategory.Interaction;
        }

        /// <summary>
        /// Gets the standard folder name for a given category.
        /// </summary>
        /// <param name="category">The mechanic category</param>
        /// <returns>Folder name (e.g., "Movement", "Physics", "Interaction")</returns>
        public static string GetCategoryFolder(MechanicCategory category)
        {
            return category switch
            {
                MechanicCategory.Movement => "Movement",
                MechanicCategory.Physics => "Physics",
                MechanicCategory.Interaction => "Interaction",
                _ => "Interaction"
            };
        }

        /// <summary>
        /// Counts how many pre-compiled keyword patterns match in the given code.
        /// </summary>
        private static int CountKeywordMatches(string code, Regex[] patterns)
        {
            int count = 0;
            foreach (var pattern in patterns)
            {
                if (pattern.IsMatch(code))
                {
                    count++;
                }
            }
            return count;
        }
    }
}
