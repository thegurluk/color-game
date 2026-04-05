using UnityEngine;
using TMPro;
using Game.Core;

namespace Game.Systems
{
    /// <summary>
    /// Visual representation of a block - handles rendering and interaction
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class BlockController : MonoBehaviour
    {
        [Header("Visual Components")]
        [SerializeField] private MeshRenderer meshRenderer;
        [SerializeField] private TextMeshPro hitText;
        [SerializeField] private Transform visualRoot;

        [Header("Animation Settings")]
        [SerializeField] private float hitScalePunch = 0.9f;
        [SerializeField] private float hitAnimDuration = 0.2f;
        [SerializeField] private float destroyAnimDuration = 0.3f;

        private Block block;
        private BlockData blockData;
        private Material materialInstance;
        private Vector3 originalScale;
        private bool isAnimating;

        private void Awake()
        {
            if (meshRenderer == null)
                meshRenderer = GetComponent<MeshRenderer>();

            if (visualRoot == null)
                visualRoot = transform;

            originalScale = visualRoot.localScale;
        }

        /// <summary>
        /// Initializes block with data
        /// </summary>
        public void Initialize(Block blockData, BlockData visualData)
        {
            this.block = blockData;
            this.blockData = visualData;

            SetupVisuals();
            UpdateHitDisplay();
        }

        /// <summary>
        /// Sets up visual appearance
        /// </summary>
        private void SetupVisuals()
        {
            if (blockData.Material != null && meshRenderer != null)
            {
                materialInstance = new Material(blockData.Material);
                meshRenderer.material = materialInstance;
            }

            // Add wizard visual indicator if needed
            if (block.IsWizardBlock)
            {
                // You can add special effects here
                // For now, just scale up slightly
                visualRoot.localScale = originalScale * 1.1f;
            }
        }

        /// <summary>
        /// Updates hit value display
        /// </summary>
        private void UpdateHitDisplay()
        {
            if (hitText != null)
            {
                hitText.text = block.CurrentHit.ToString();

                // Change color based on hit count
                if (block.CurrentHit <= 1)
                    hitText.color = Color.green;
                else if (block.CurrentHit <= 3)
                    hitText.color = Color.yellow;
                else
                    hitText.color = Color.red;
            }
        }

        /// <summary>
        /// Called when block is hit
        /// </summary>
        public void OnBlockHit()
        {
            if (isAnimating) return;

            block.Hit();
            UpdateHitDisplay();

            if (block.IsDestroyed)
            {
                PlayDestroyAnimation();
            }
            else
            {
                PlayHitAnimation();
            }

            GameEvents.BlockHit(block);
        }

        /// <summary>
        /// Multiplies hit value (for wizard fail)
        /// </summary>
        public void MultiplyHit(int multiplier)
        {
            block.MultiplyHit(multiplier);
            UpdateHitDisplay();
            PlayHitAnimation();
        }

        /// <summary>
        /// Plays hit animation
        /// </summary>
        private void PlayHitAnimation()
        {
            if (isAnimating) return;
            StopAllCoroutines();
            StartCoroutine(HitAnimationCoroutine());
        }

        private System.Collections.IEnumerator HitAnimationCoroutine()
        {
            isAnimating = true;

            Vector3 targetScale = originalScale * hitScalePunch;
            float elapsed = 0f;

            // Scale down
            while (elapsed < hitAnimDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (hitAnimDuration / 2f);
                visualRoot.localScale = Vector3.Lerp(originalScale, targetScale, t);
                yield return null;
            }

            // Scale back up
            elapsed = 0f;
            while (elapsed < hitAnimDuration / 2f)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / (hitAnimDuration / 2f);
                visualRoot.localScale = Vector3.Lerp(targetScale, originalScale, t);
                yield return null;
            }

            visualRoot.localScale = originalScale;
            isAnimating = false;
        }

        /// <summary>
        /// Plays destroy animation
        /// </summary>
        private void PlayDestroyAnimation()
        {
            if (isAnimating) return;
            StopAllCoroutines();
            StartCoroutine(DestroyAnimationCoroutine());
        }

        private System.Collections.IEnumerator DestroyAnimationCoroutine()
        {
            isAnimating = true;

            Vector3 startScale = visualRoot.localScale;
            float elapsed = 0f;

            // Scale down and fade out
            while (elapsed < destroyAnimDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / destroyAnimDuration;

                visualRoot.localScale = Vector3.Lerp(startScale, Vector3.zero, t);

                // Fade material if possible
                if (materialInstance != null && materialInstance.HasProperty("_Color"))
                {
                    Color col = materialInstance.color;
                    col.a = 1f - t;
                    materialInstance.color = col;
                }

                yield return null;
            }

            // Notify that block is destroyed
            GameEvents.BlockDestroyed(block);

            // Destroy GameObject
            Destroy(gameObject);
        }

        /// <summary>
        /// Highlights block
        /// </summary>
        public void SetHighlight(bool highlighted)
        {
            if (materialInstance != null && blockData != null)
            {
                if (highlighted)
                {
                    materialInstance.SetColor("_EmissionColor", blockData.HighlightColor);
                }
                else
                {
                    materialInstance.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        /// <summary>
        /// Gets the block data
        /// </summary>
        public Block GetBlock()
        {
            return block;
        }

        private void OnDestroy()
        {
            if (materialInstance != null)
            {
                Destroy(materialInstance);
            }
        }

        private void OnMouseEnter()
        {
            // Optional: show highlight on hover
            // SetHighlight(true);
        }

        private void OnMouseExit()
        {
            // Optional: remove highlight
            // SetHighlight(false);
        }
    }
}
