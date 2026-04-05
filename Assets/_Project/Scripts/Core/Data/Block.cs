using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Runtime block data - represents a single block on the grid
    /// </summary>
    [System.Serializable]
    public class Block
    {
        public BlockColor Color { get; private set; }
        public int CurrentHit { get; private set; }
        public Vector2Int GridPosition { get; private set; }
        public bool IsWizardBlock { get; set; }
        public bool IsDestroyed => CurrentHit <= 0;

        public Block(BlockColor color, int hitValue, Vector2Int position, bool isWizardBlock = false)
        {
            Color = color;
            CurrentHit = hitValue;
            GridPosition = position;
            IsWizardBlock = isWizardBlock;
        }

        /// <summary>
        /// Decreases hit value by 1
        /// </summary>
        public void Hit()
        {
            if (CurrentHit > 0)
            {
                CurrentHit--;
            }
        }

        /// <summary>
        /// Multiplies hit value (used when wizard fails)
        /// </summary>
        public void MultiplyHit(int multiplier)
        {
            CurrentHit *= multiplier;
        }

        /// <summary>
        /// Updates grid position
        /// </summary>
        public void UpdatePosition(Vector2Int newPosition)
        {
            GridPosition = newPosition;
        }
    }
}
