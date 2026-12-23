// src/ChiikawaDesktopPet.Core/Stats/PetReactionAnimationResolver.cs
using System;
using System.Collections.Generic;

namespace ChiikawaDesktopPet.Core.Stats;

/// <summary>
/// Resolves a semantic reaction animation intent (e.g. "cheer", "wave", "sleep") against a
/// character's actual available in-place animations so characters with smaller animation sets
/// (such as chiikawa having "tapdance") still animate smoothly instead of staying motionless.
/// </summary>
public static class PetReactionAnimationResolver
{
    private static readonly string[][] SemanticGroups =
    [
        // Celebration / Achievement / Joy
        [
            "yay", "cheer", "cheers", "party", "congrats", "tapdance", "dance", "danceswirl",
            "sillydance", "grassdance", "liondance", "bounce", "hop", "sparkle", "praise",
            "reward", "thumbsup", "saikou", "yahoo", "clap", "rainbow", "pompom", "heart",
            "hug", "hugheart", "lovehug", "cuddle", "laugh", "giggle", "music", "sing"
        ],
        // Greeting / Morning / Evening
        [
            "wave", "hi", "bow", "salute", "bye", "ok", "roger", "nod", "peek", "thanks", "polite"
        ],
        // Rest / Sleep / Late Night
        [
            "sleep", "nap", "goodnight", "night", "dream", "lazy", "sit", "sitheart", "slump", "sigh", "melt", "gohome"
        ],
        // Break / Stretch / Hydrate
        [
            "stretch", "drink", "coffee", "boba", "eat", "ramen", "watermelon", "towel", "wiggle", "hop", "bounce", "tapdance", "dance"
        ],
        // Alert / Quota / Gentle Nudge
        [
            "clock", "panic", "sweat", "shock", "stare", "gasp", "poke", "think", "grumble", "nod", "wave"
        ]
    ];

    private static readonly string[] GenericFallbackPriority =
    [
        "tapdance", "dance", "wave", "hi", "yay", "cheer", "bounce", "hop", "sparkle", "nod"
    ];

    public static string? ResolveAnimation(
        string? preferredAnimation,
        IReadOnlyList<string>? availableInPlaceAnimations)
    {
        if (availableInPlaceAnimations == null || availableInPlaceAnimations.Count == 0)
        {
            return null;
        }

        // Build lookup preserving original casing
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < availableInPlaceAnimations.Count; i++)
        {
            string anim = availableInPlaceAnimations[i];
            if (!string.IsNullOrWhiteSpace(anim) && !lookup.ContainsKey(anim))
            {
                lookup[anim] = anim;
            }
        }
        if (lookup.Count == 0)
        {
            return null;
        }

        string trimmed = preferredAnimation?.Trim() ?? string.Empty;

        // 1. Exact match
        if (!string.IsNullOrEmpty(trimmed) && lookup.TryGetValue(trimmed, out string? exact))
        {
            return exact;
        }

        // 2. Same semantic group match
        if (!string.IsNullOrEmpty(trimmed))
        {
            foreach (var group in SemanticGroups)
            {
                if (!ContainsIgnoreCase(group, trimmed)) continue;
                foreach (var candidate in group)
                {
                    if (lookup.TryGetValue(candidate, out string? semanticMatch))
                    {
                        return semanticMatch;
                    }
                }
            }
        }

        // 3. Generic upbeat fallback
        foreach (var candidate in GenericFallbackPriority)
        {
            if (lookup.TryGetValue(candidate, out string? genericMatch))
            {
                return genericMatch;
            }
        }

        // 4. First available in-place animation
        foreach (var anim in availableInPlaceAnimations)
        {
            if (!string.IsNullOrWhiteSpace(anim))
            {
                return anim;
            }
        }

        return null;
    }

    private static bool ContainsIgnoreCase(string[] items, string value)
    {
        for (int i = 0; i < items.Length; i++)
        {
            if (string.Equals(items[i], value, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
