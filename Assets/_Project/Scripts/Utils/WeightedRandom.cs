using System.Collections.Generic;
using UnityEngine;

namespace Game.Utils
{
    /// <summary>
    /// Utility for weighted random selection
    /// </summary>
    public static class WeightedRandom
    {
        /// <summary>
        /// Picks a random item based on weights
        /// </summary>
        public static T Pick<T>(List<T> items, List<float> weights)
        {
            if (items == null || weights == null || items.Count == 0 || items.Count != weights.Count)
            {
                Debug.LogError("Invalid input for weighted random");
                return default(T);
            }

            float totalWeight = 0f;
            foreach (float weight in weights)
            {
                totalWeight += weight;
            }

            if (totalWeight <= 0f)
            {
                return items[0];
            }

            float randomValue = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            for (int i = 0; i < items.Count; i++)
            {
                cumulative += weights[i];
                if (randomValue < cumulative)
                {
                    return items[i];
                }
            }

            return items[items.Count - 1];
        }

        /// <summary>
        /// Normalizes weights to sum to 1.0
        /// </summary>
        public static List<float> NormalizeWeights(List<float> weights)
        {
            float total = 0f;
            foreach (float w in weights) total += w;

            if (total <= 0f) return weights;

            List<float> normalized = new List<float>();
            foreach (float w in weights)
            {
                normalized.Add(w / total);
            }

            return normalized;
        }
    }
}
